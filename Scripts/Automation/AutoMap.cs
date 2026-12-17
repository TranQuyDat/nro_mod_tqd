using System;
using System.Collections.Generic;
using UnityEngine;

public class AutoMap
{
    private enum Step { Ready, Acting, WaitingForMap }

    private readonly List<MapEdge> route = new List<MapEdge>();
    private readonly CalichHandler calichHandler = new CalichHandler();
    private CharMod charMod;
    private Step step;
    private int targetMapId;
    private int activeMapId;
    private int npcOptionIndex;
    private float nextActionTime;
    private bool initialized;
    private bool running;

    internal void Initialize(CharMod characterMod)
    {
        if (initialized)
            return;

        charMod = characterMod;
        GameEvents.OnSendChat += HandleChat;
        initialized = true;
    }

    public void Shutdown()
    {
        StopAutoMap();
        if (!initialized)
            return;

        GameEvents.OnSendChat -= HandleChat;
        initialized = false;
    }

    public void LoadData()
    {
        MapRouteStore.LoadData();
    }

    public bool AutoMapTo(int mapId)
    {
        StopAutoMap();
        targetMapId = mapId;
        activeMapId = TileMap.mapID;

        if (activeMapId == targetMapId)
        {
            ShowInfo("Đã ở map đích!");
            return true;
        }
        if (!FindRoute(activeMapId, targetMapId, route))
        {
            ShowInfo("Không tìm thấy đường đi!");
            return false;
        }

        ShowInfo("Đã tìm thấy " + route.Count + " bước");
        running = true;
        GameEvents.OnUpdate += OnUpdate;
        return true;
    }

    public void StopAutoMap()
    {
        bool wasRunning = running;
        if (wasRunning)
        {
            GameEvents.OnUpdate -= OnUpdate;
            Char.isLockKey = false;
            GameScr gameScreen = GameScr.gI();
            if (gameScreen != null)
                gameScreen.isLockKey = false;
            if (charMod != null)
                charMod.StopMovement();

            if (GameCanvas.menu != null)
                GameCanvas.menu.showMenu = false;
            ChatPopup.currChatPopup = null;
            ChatPopup.serverChatPopUp = null;
            InfoDlg.hide();
            if (GameCanvas.currentDialog != null)
                GameCanvas.endDlg();
            GameCanvas.clearAllPointerEvent();

            Char character = Char.myCharz();
            if (character != null)
            {
                character.isTeleport = false;
                character.isHide = false;
                character.statusMe = Char.A_STAND;

                GameScr.cmtoX = character.cx - GameScr.gW2;
                GameScr.cmtoY = character.cy - GameScr.gH23;
                GameScr.cmx = GameScr.cmtoX;
                GameScr.cmy = GameScr.cmtoY;
                GameScr.cmvx = 0;
                GameScr.cmvy = 0;
            }
        }

        running = false;
        route.Clear();
        step = Step.Ready;
        calichHandler.Reset();
        npcOptionIndex = 0;
        nextActionTime = 0f;
    }

    private bool HandleChat(string text)
    {
        if (string.IsNullOrEmpty(text))
            return false;

        string command = text.Trim();
        if (!command.StartsWith("automap", StringComparison.OrdinalIgnoreCase))
            return false;

        int mapId;
        if (int.TryParse(command.Substring(7).Trim(), out mapId))
            AutoMapTo(mapId);
        else
            ShowInfo("Sai cú pháp: automap[idmap]");

        ChatTextField.gI().isShow = false;
        return true;
    }

    private void OnUpdate()
    {
        if (!running)
            return;

        int mapId = TileMap.mapID;
        if (mapId != activeMapId)
        {
            if (!CheckMapLoadDataAll())
                return;

            int expectedNextMapId = activeMapId;
            if (route.Count > 0 && (route[0].type == 0 || route[0].type == 1))
            {
                expectedNextMapId = route[0].nextMapId;
                route.RemoveAt(0);
            }

            activeMapId = mapId;
            step = Step.Ready;
            nextActionTime = 0f;
            npcOptionIndex = 0;
            if (calichHandler.IsActive)
            {
                if (mapId != expectedNextMapId)
                    route.Clear();
            }
            else
            {
                wrongRoute(expectedNextMapId);
            }
            return;
        }

        Char character = Char.myCharz();
        if (character != null && character.isTeleport)
            return;

        if (mapId == targetMapId && !calichHandler.IsActive && route.Count == 0)
        {
            StopAutoMap();
            ShowInfo("Đã đến map đích!");
            return;
        }

        if (!CheckMapLoadDataAll() || Time.realtimeSinceStartup < nextActionTime)
            return;
        if (step == Step.Ready && ModLoader.IsGameBusy())
            return;

        if (calichHandler.Process(
            route,
            mapId,
            FindRoute,
            () => StopWithError("Không tìm thấy NPC Calich!")))
        {
            if (running && calichHandler.IsActive && route.Count > 0)
                stepMap(mapId);
            return;
        }

        stepMap(mapId);
    }

    private void stepMap(int mapId)
    {
        if (route.Count == 0)
        {
            if (mapId == targetMapId)
            {
                StopAutoMap();
                ShowInfo("Đã đến map đích!");
                return;
            }
            if (!FindRoute(mapId, targetMapId, route))
            {
                StopWithError("Không tìm thấy đường từ map " + mapId + ".");
                return;
            }
        }

        if (route[0].currentMapId != mapId)
        {
            if (calichHandler.IsActive)
            {
                route.Clear();
                return;
            }

            if (!FindRoute(mapId, targetMapId, route))
            {
                StopWithError("Không tìm thấy đường từ map " + mapId + ".");
                return;
            }
        }

        ChangeMap(0);
    }

    private void ChangeMap(int edgeIndex)
    {
        if (edgeIndex < 0 || edgeIndex >= route.Count)
            return;

        if (route[edgeIndex].type == 0)
            HandleWaypoint(route[edgeIndex].x, route[edgeIndex].y);
        else if (route[edgeIndex].type == 1)
            HandleNpc(route[edgeIndex].npcId);
    }

    private void HandleWaypoint(int x, int y)
    {
        Char character = Char.myCharz();
        if (character == null)
        {
            StopWithError("Không tìm thấy nhân vật để tới waypoint.");
            return;
        }

        int targetX = x + (x < character.cx ? 25 : -25);
        if (step == Step.Ready)
        {
            if (!Teleport(targetX, y))
                return;
            step = Step.Acting;
            nextActionTime = Time.realtimeSinceStartup + 1f;
            return;
        }
        if (Time.realtimeSinceStartup < nextActionTime)
            return;

        if (step == Step.WaitingForMap)
            step = Step.Acting;

        long dx = (long)character.cx - targetX;
        long dy = (long)character.cy - y;
        if (dx * dx + dy * dy > 900)
        {
            if (Teleport(targetX, y))
            {
                step = Step.Acting;
                nextActionTime = Time.realtimeSinceStartup + 1f;
            }
            return;
        }

        Waypoint waypoint = GetNearestWaypoint(x, y);
        if (waypoint == null || waypoint.popup == null || waypoint.popup.command == null)
        {
            StopWithError("Không tìm thấy lệnh waypoint tại tọa độ đã lưu.");
            return;
        }
        waypoint.popup.command.performAction();
        step = Step.WaitingForMap;
        nextActionTime = Time.realtimeSinceStartup + 1f;
    }

    private void HandleNpc(int npcId)
    {
        MapEdge edge = null;
        for (int i = 0; i < route.Count; i++)
        {
            if (route[i].type == 1 && route[i].npcId == npcId)
            {
                edge = route[i];
                break;
            }
        }

        if (step == Step.Ready)
        {
            Npc npc = GameScr.findNPCInMap((short)npcId);
            if (npc == null)
            {
                StopWithError("Không tìm thấy NPC " + npcId + ".");
                return;
            }
            if (!Teleport(npc.cx, npc.cy - 3))
                return;
            Service.gI().openMenu((short)npcId);
            step = Step.Acting;
            nextActionTime = Time.realtimeSinceStartup + 1f;
            return;
        }
        if (step == Step.WaitingForMap || Time.realtimeSinceStartup < nextActionTime)
            return;

        if (edge != null && edge.selectIndices != null && npcOptionIndex < edge.selectIndices.Count)
        {
            Service.gI().confirmMenu((short)npcId,
                (sbyte)edge.selectIndices[npcOptionIndex++]);
            ChatPopup.currChatPopup = null;
            nextActionTime = Time.realtimeSinceStartup +
                (npcOptionIndex < edge.selectIndices.Count ? 0.45f : 0f);
            return;
        }

        if (GameCanvas.menu != null)
            GameCanvas.menu.showMenu = false;
        Char.isLockKey = false;
        ChatPopup.currChatPopup = null;
        ChatPopup.serverChatPopUp = null;
        InfoDlg.hide();
        if (GameCanvas.currentDialog != null)
            GameCanvas.endDlg();
        step = Step.WaitingForMap;
    }

    private void wrongRoute(int nextMapId)
    {
        int mapId = TileMap.mapID;
        bool isWrongMap = mapId != nextMapId;
        if (!isWrongMap)
            return;

        if (!FindRoute(mapId, targetMapId, route))
        {
            StopWithError("Không tìm thấy đường từ map " + mapId + " đến map " + targetMapId + ".");
            return;
        }

        ShowInfo("Đã sang map khác dự kiến, đang tìm lại đường đi.");
    }

    private bool FindRoute(int startMapId, int destinationMapId, List<MapEdge> result)
    {
        result.Clear();
        if (startMapId == destinationMapId)
            return true;

        for (int pass = 0; pass < 2; pass++)
        {
            Queue<int> queue = new Queue<int>();
            HashSet<int> visited = new HashSet<int> { startMapId };
            Dictionary<int, MapEdge> parents = new Dictionary<int, MapEdge>();
            queue.Enqueue(startMapId);

            while (queue.Count > 0 && !visited.Contains(destinationMapId))
            {
                int mapId = queue.Dequeue();
                foreach (MapEdge edge in MapRouteStore.Edges)
                {
                    if (pass == 0 && CalichHandler.IsCalichEdge(edge))
                        continue;
                    if (edge.currentMapId != mapId || !visited.Add(edge.nextMapId))
                        continue;

                    parents[edge.nextMapId] = edge;
                    queue.Enqueue(edge.nextMapId);
                }
            }

            if (!visited.Contains(destinationMapId))
                continue;

            for (int mapId = destinationMapId; mapId != startMapId;)
            {
                MapEdge edge = parents[mapId];
                result.Add(edge);
                mapId = edge.currentMapId;
            }

            result.Reverse();
            return true;
        }

        return false;
    }

    private bool Teleport(int x, int y)
    {
        if (!CheckMapLoadDataAll())
            return false;
        if (charMod != null && charMod.TeleportTo(x, y))
            return true;

        StopWithError("Không thể cập nhật vị trí nhân vật.");
        return false;
    }

    private bool CheckMapLoadDataAll()
    {
        return GameScr.isLoadAllData;
    }

    private Waypoint GetNearestWaypoint(int x, int y)
    {
        Waypoint nearest = null;
        long nearestDistance = long.MaxValue;
        int count = TileMap.vGo == null ? 0 : TileMap.vGo.size();
        for (int i = 0; i < count; i++)
        {
            Waypoint waypoint = TileMap.vGo.elementAt(i) as Waypoint;
            if (waypoint == null)
                continue;

            long dx = x - ((waypoint.minX + waypoint.maxX) >> 1);
            long dy = y - ((waypoint.minY + waypoint.maxY) >> 1);
            long distance = dx * dx + dy * dy;
            if (distance < nearestDistance)
            {
                nearest = waypoint;
                nearestDistance = distance;
            }
        }
        return nearest;
    }

    private void StopWithError(string message)
    {
        StopAutoMap();
        ShowInfo(message);
    }

    private static void ShowInfo(string message)
    {
        GameScr.info1.addInfo(message, 0);
    }
}
