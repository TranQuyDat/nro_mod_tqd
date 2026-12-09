using System;
using System.Collections.Generic;
using UnityEngine;

public class AutoMap
{
    private enum Step { Idle, Acting, WaitMap }

    private const float MapLoadDelay = 1.5f;
    private const int CalichNpcId = 38;
    // Thay/bổ sung ID các map Calich thường xuất hiện theo thứ tự ưu tiên.
    private static readonly int[] CalichMapIds = { 27, 28, 29 };

    private readonly List<MapEdge> route = new List<MapEdge>();
    private CharMod charMod;
    private Step step;
    private MapEdge edge;
    private int targetMapId;
    private int calichIdx;
    private int activeMapId;
    private int npcOptionIdx;
    private float nextTime;
    private bool inited;
    private bool running;

    internal void Initialize(CharMod characterMod)
    {
        if (inited) return;
        charMod = characterMod;
        GameEvents.OnSendChat += OnChat;
        inited = true;
    }

    public void Shutdown()
    {
        StopAutoMap();
        if (!inited) return;
        GameEvents.OnSendChat -= OnChat;
        inited = false;
    }

    public void LoadData() => MapRouteStore.LoadData();

    public bool AutoMapTo(int requestedMapId)
    {
        StopAutoMap();
        targetMapId = requestedMapId;
        activeMapId = TileMap.mapID;

        if (TileMap.mapID == requestedMapId)
        {
            GameScr.info1.addInfo("Đã ở map đích!", 0);
            return true;
        }

        FindRoute(TileMap.mapID, requestedMapId);
        if (route.Count == 0)
        {
            GameScr.info1.addInfo("Không tìm thấy đường đi!", 0);
            return false;
        }

        GameScr.info1.addInfo("Đã tìm thấy " + route.Count + " bước", 0);
        running = true;
        step = Step.Idle;
        GameEvents.OnUpdate += OnUpdate;
        return true;
    }

    public void StopAutoMap()
    {
        if (running) GameEvents.OnUpdate -= OnUpdate;
        running = false;
        step = Step.Idle;
        edge = null;
        calichIdx = 0;
        route.Clear();
    }

    public Waypoint GetNearestWaypoint(int x, int y)
    {
        int count = TileMap.vGo == null ? 0 : TileMap.vGo.size();
        Waypoint nearest = null;
        long best = long.MaxValue;
        for (int i = 0; i < count; i++)
        {
            Waypoint wp = TileMap.vGo.elementAt(i) as Waypoint;
            if (wp == null) continue;
            long dx = x - ((wp.minX + wp.maxX) >> 1);
            long dy = y - ((wp.minY + wp.maxY) >> 1);
            long d2 = dx * dx + dy * dy;
            if (d2 < best) { best = d2; nearest = wp; }
        }
        return nearest;
    }

    private void Fail(string msg)
    {
        StopAutoMap();
        GameScr.info1.addInfo(msg, 0);
    }

    private bool OnChat(string text)
    {
        if (string.IsNullOrEmpty(text)) return false;
        string cmd = text.Trim();
        if (!cmd.StartsWith("automap", StringComparison.OrdinalIgnoreCase)) return false;

        int mapId;
        if (int.TryParse(cmd.Substring(7).Trim(), out mapId))
            AutoMapTo(mapId);
        else
            GameScr.info1.addInfo("Sai cú pháp: automap[idmap]", 0);

        ChatTextField.gI().isShow = false;
        return true;
    }

    private bool MoveToMap(int fromMapId, int toMapId)
    {
        if (fromMapId == toMapId) return true;
        if (route.Count == 0 || route[0].currentMapId != fromMapId || route[route.Count - 1].nextMapId != toMapId)
        {
            FindRoute(fromMapId, toMapId);
            if (route.Count == 0) return false;
        }
        MapEdge hop = route[0];
        if (hop.type == 1)
        {
            Npc n = GameScr.findNPCInMap((short)hop.npcId);
            if (n == null || !charMod.TeleportTo(n.cx, n.cy - 3)) return false;
            Service.gI().openMenu((short)hop.npcId);
        }
        else
        {
            Char me = Char.myCharz();
            if (me == null) return false;
            int dir = hop.x < me.cx ? 1 : -1;
            if (!charMod.TeleportTo(hop.x + dir * 25, hop.y)) return false;
        }
        activeMapId = fromMapId;
        step = Step.Acting;
        nextTime = Time.realtimeSinceStartup + 1f;
        return true;
    }

    private void OnUpdate()
    {
        if (!running) return;

        int curMap = TileMap.mapID;
        if (curMap == targetMapId) { Fail("Đã đến map đích!"); return; }
        if (HandleMapTransition(curMap)) return;
        if (WaitForMapLoad(curMap)) return;

        if (step == Step.WaitMap)
        {
            UpdateWaitMap();
            return;
        }

        if (Time.realtimeSinceStartup < nextTime) return;
        if (step == Step.Idle && ModLoader.IsGameBusy()) return;

        if (step == Step.Idle)
        {
            StartNextHop(curMap);
            return;
        }

        UpdateCurrentEdge();
    }

    // Xử lý việc map đổi sau khi hoàn tất một chặng.
    private bool HandleMapTransition(int curMap)
    {
        if (edge == null || step != Step.WaitMap || curMap == activeMapId) return false;

        bool isCalichSearchHop = edge.type == 1 &&
            edge.npcId == CalichNpcId && route.Count > 0;
        MapEdge completedEdge = isCalichSearchHop ? route[0] : edge;
        bool wrongMap = curMap != completedEdge.nextMapId;

        if (isCalichSearchHop)
        {
            if (!wrongMap)
                route.RemoveAt(0);
            else
            {
                route.Clear();
                int searchMap = CalichMapIds[calichIdx];
                if (curMap != searchMap)
                {
                    FindRoute(curMap, searchMap);
                    if (route.Count == 0)
                    {
                        calichIdx++;
                        nextTime = Time.realtimeSinceStartup + 0.3f;
                    }
                }
                GameScr.info1.addInfo("Đã sang map khác dự kiến, đang tìm lại đường đến map Calich.", 0);
            }
        }
        else
        {
            edge = null;
            if (wrongMap)
            {
                FindRoute(curMap, targetMapId);
                if (route.Count == 0)
                {
                    Fail("Đã sang map " + curMap + " nhưng không tìm thấy đường đến map " + targetMapId + ".");
                    return true;
                }
                GameScr.info1.addInfo("Đã sang map khác dự kiến, đang tìm lại đường đi.", 0);
            }
        }

        step = Step.Idle;
        nextTime = 0f;
        return false;
    }

    // Chờ dữ liệu map tải xong rồi mới bắt đầu thời gian ổn định.
    private bool WaitForMapLoad(int curMap)
    {
        if (curMap != activeMapId && !GameScr.isLoadAllData) return true;
        if (nextTime == 0f)
        {
            nextTime = Time.realtimeSinceStartup + MapLoadDelay;
            return true;
        }
        if (Time.realtimeSinceStartup < nextTime) return true;

        activeMapId = curMap;
        nextTime = 0f;
        return false;
    }

    // Thử lại waypoint nếu map vẫn chưa chuyển.
    private void UpdateWaitMap()
    {
        if (Time.realtimeSinceStartup < nextTime) return;

        MapEdge retryEdge = edge;
        if (edge != null && edge.type == 1 && edge.npcId == CalichNpcId &&
            route.Count > 0 && route[0].currentMapId == activeMapId)
            retryEdge = route[0];

        if (retryEdge == null || retryEdge.type == 1) return;

        Char me = Char.myCharz();
        if (me == null) { Fail("Không tìm thấy nhân vật để tới waypoint."); return; }

        int dir = retryEdge.x < me.cx ? 1 : -1;
        int targetX = retryEdge.x + dir * 25;
        long dx = (long)me.cx - targetX;
        long dy = (long)me.cy - retryEdge.y;
        if (dx * dx + dy * dy > 30L * 30L)
        {
            if (!charMod.TeleportTo(targetX, retryEdge.y)) { Fail("Không thể cập nhật vị trí nhân vật."); return; }
            step = Step.Acting;
        }
        else
        {
            Waypoint wp = GetNearestWaypoint(retryEdge.x, retryEdge.y);
            if (wp == null || wp.popup == null || wp.popup.command == null)
            {
                Fail("Không tìm thấy lệnh waypoint tại tọa độ đã lưu.");
                return;
            }
            wp.popup.command.performAction();
        }
        nextTime = Time.realtimeSinceStartup + 1f;
    }

    // Chọn và bắt đầu chặng kế tiếp.
    private void StartNextHop(int curMap)
    {
        if (edge == null)
        {
            if (route.Count == 0 || route[0].currentMapId != curMap)
            {
                FindRoute(curMap, targetMapId);
                if (route.Count == 0) { Fail("Không tìm thấy đường từ map " + curMap + "."); return; }
            }
            edge = route[0];
            route.RemoveAt(0);
            calichIdx = 0;
            npcOptionIdx = 0;
        }

        if (edge.type == 1 && edge.npcId == CalichNpcId)
        {
            if (calichIdx >= CalichMapIds.Length) { Fail("Đã tìm hết các map nhưng không thấy NPC Calich."); return; }
            int searchMap = CalichMapIds[calichIdx];
            if (curMap != searchMap)
            {
                if (!MoveToMap(curMap, searchMap)) { Fail("Không thể di chuyển tới map tìm Calich (" + searchMap + ")."); }
                return;
            }
            Npc calich = GameScr.findNPCInMap((short)edge.npcId);
            if (calich == null) { route.Clear(); calichIdx++; nextTime = Time.realtimeSinceStartup + 0.3f; return; }
            route.Clear();
            activeMapId = curMap;
            if (!charMod.TeleportTo(calich.cx, calich.cy - 3)) { Fail("Không thể cập nhật vị trí nhân vật."); return; }
            Service.gI().openMenu((short)edge.npcId);
            step = Step.Acting;
            nextTime = Time.realtimeSinceStartup + 1f;
            return;
        }

        if (edge.type == 1)
        {
            Npc npc = GameScr.findNPCInMap((short)edge.npcId);
            if (npc == null) { Fail("Không tìm thấy NPC " + edge.npcId + " ở map " + edge.currentMapId + "."); return; }
            activeMapId = curMap;
            if (!charMod.TeleportTo(npc.cx, npc.cy - 3)) { Fail("Không thể cập nhật vị trí nhân vật."); return; }
            Service.gI().openMenu((short)edge.npcId);
            step = Step.Acting;
            nextTime = Time.realtimeSinceStartup + 1f;
        }
        else
        {
            Char me = Char.myCharz();
            if (me == null) { Fail("Không tìm thấy nhân vật để đi tới waypoint."); return; }
            int dir = edge.x < me.cx ? 1 : -1;
            activeMapId = curMap;
            if (!charMod.TeleportTo(edge.x + dir * 25, edge.y)) { Fail("Không thể cập nhật vị trí nhân vật."); return; }
            step = Step.Acting;
            nextTime = Time.realtimeSinceStartup + 1f;
        }
    }

    // Thực hiện tương tác NPC hoặc kích hoạt waypoint của chặng hiện tại.
    private void UpdateCurrentEdge()
    {
        MapEdge actionEdge = edge;
        if (edge.type == 1 && edge.npcId == CalichNpcId &&
            step == Step.Acting && route.Count > 0 &&
            route[0].currentMapId == activeMapId)
            actionEdge = route[0];

        if (actionEdge.type == 1)
        {
            if (actionEdge.selectIndices != null && npcOptionIdx < actionEdge.selectIndices.Count)
            {
                Service.gI().confirmMenu((short)actionEdge.npcId, (sbyte)actionEdge.selectIndices[npcOptionIdx++]);
                ChatPopup.currChatPopup = null;
                nextTime = Time.realtimeSinceStartup + (npcOptionIdx < actionEdge.selectIndices.Count ? 0.45f : 0f);
                return;
            }
            if (GameCanvas.menu != null) GameCanvas.menu.showMenu = false;
            Char.isLockKey = false;
            ChatPopup.currChatPopup = null;
            ChatPopup.serverChatPopUp = null;
            InfoDlg.hide();
            if (GameCanvas.currentDialog != null) GameCanvas.endDlg();
            step = Step.WaitMap;
        }
        else
        {
            Waypoint wp = GetNearestWaypoint(actionEdge.x, actionEdge.y);
            if (wp == null)
            {
                Fail("Không tìm thấy lệnh waypoint tại tọa độ đã lưu.");
                return;
            }
            wp.popup.command.performAction();
            step = Step.WaitMap;
            nextTime = Time.realtimeSinceStartup + 1f;
        }
    }

    private void FindRoute(int startMapId, int destinationMapId)
    {
        route.Clear();
        if (startMapId == destinationMapId) return;
        Queue<int> q = new Queue<int>();
        HashSet<int> visited = new HashSet<int>();
        Dictionary<int, int> parent = new Dictionary<int, int>();

        q.Enqueue(startMapId);
        visited.Add(startMapId);
        while (q.Count > 0)
        {
            int cur = q.Dequeue();
            if (cur == destinationMapId)
            {
                while (parent.ContainsKey(cur))
                {
                    int p = parent[cur];
                    MapEdge found = MapRouteStore.Edges.Find(c => c.currentMapId == p && c.nextMapId == cur);
                    if (found == null) { route.Clear(); return; }
                    route.Add(found);
                    cur = p;
                }
                route.Reverse();
                return;
            }
            foreach (MapEdge e in MapRouteStore.Edges)
            {
                if (e.currentMapId == cur && visited.Add(e.nextMapId))
                {
                    parent[e.nextMapId] = cur;
                    q.Enqueue(e.nextMapId);
                }
            }
        }
    }
}
