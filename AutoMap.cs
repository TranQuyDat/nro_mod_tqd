using BepInEx;
using HarmonyLib;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;

public class AutoMap
{
    public static List<MapEdge> allEdges = MapRouteStore.Edges;

    private static List<MapEdge> routeEdge = new List<MapEdge>();

    private static bool CanAutoMap;
    private static Coroutine autoMapCoroutine;
    private CharMod charMod;

    // Đọc dữ liệu bản đồ
    public void LoadData()
    {
        charMod = ModLoader.Instance.charMod;
        MapRouteStore.LoadData();
    }

    // Bắt đầu AutoMap
    public void StartAutoMap(int mapid)
    {
        if (autoMapCoroutine != null)
            return;

        if (ModLoader.Instance == null)
        {
            GameScr.info1.addInfo("ModLoader chưa khởi tạo!", 0);
            return;
        }

        CanAutoMap = true;
        autoMapCoroutine =
            ModLoader.Instance.StartCoroutine(AutoMapRoutine(mapid));
    }

    // Dừng AutoMap
    public void StopAutoMap()
    {
        CanAutoMap = false;

        if (autoMapCoroutine != null &&
            ModLoader.Instance != null)
        {
            ModLoader.Instance.StopCoroutine(autoMapCoroutine);
        }

        autoMapCoroutine = null;
    }

    // Chạy từng cạnh cho tới khi game xác nhận đã chuyển map.
    private IEnumerator AutoMapRoutine(int mapid)
    {
        MapEdge curEdge;
        Char c = Char.myCharz();
        int curmapId = routeEdge[0].currentMapId;

        while(routeEdge.Count > 0)
        {
            while (ModLoader.IsGameBusy())
            {
                yield return new WaitForSeconds(1);
            }

            curEdge = routeEdge[0];
            if(curEdge.type == 1)
            {
// xu ly npc
                Npc npc = GameScr.findNPCInMap((short)curEdge.npcId);
                if (npc == null) continue;


                charMod.TeleportTo(npc.cx, npc.cy-3);
                yield return new WaitForSecondsRealtime(2f);

                Service.gI().openMenu((short)curEdge.npcId);
                yield return new WaitForSecondsRealtime(1f);
    
                foreach (var select in curEdge.selectIndices)
                {
                    Service.gI().confirmMenu((short)curEdge.npcId, (sbyte)select);
                    ChatPopup.currChatPopup = null;
                    yield return new WaitForSecondsRealtime(0.45f);
                }

                // Dọn sạch cả 2 loại giao diện menu ở client sau khi chọn xong
                if (GameCanvas.menu != null) GameCanvas.menu.showMenu = false;

                Char.isLockKey = false;
                ChatPopup.currChatPopup = null;
                ChatPopup.serverChatPopUp = null;
                InfoDlg.hide();
                GameCanvas.endDlg();




            }
            else
            {
                int k = (curEdge.x < c.cx)?1:-1;
                charMod.TeleportTo(curEdge.x+(k*25),curEdge.y);
                yield return new WaitForSecondsRealtime(1f);

                var w = GetNearestWaypoint(curEdge.x,curEdge.y);
                if (w != null && w.popup != null && w.popup.command != null)
                {
                    w.popup.command.performAction();
                    yield return new WaitForSecondsRealtime(2f);
                    charMod.StopMovement();
                }             
            }

            if(curEdge.nextMapId == TileMap.mapID)
            {
                routeEdge.RemoveAt(0);
                if(TileMap.mapID == mapid)
                {
                    GameScr.info1.addInfo("Đã ở map đích!", 0);
                    break;
                }
                curmapId = routeEdge[0].currentMapId;
            }
            else if(curEdge.nextMapId != TileMap.mapID && curmapId != curEdge.currentMapId)
            {
                // neu di sai duong 
                BFS(mapid);
            }

            
        }
    }


    public Waypoint GetNearestWaypoint(int x, int y)
    {
        int count = TileMap.vGo?.size() ?? 0;
        if (count == 0) return null;

        Waypoint nearest = null;
        long minDist = long.MaxValue;

        for (int i = 0; i < count; i++)
        {
            if (!(TileMap.vGo.elementAt(i) is Waypoint w)) continue;

            long dx = x - ((w.minX + w.maxX) >> 1);
            long dy = y - ((w.minY + w.maxY) >> 1);
            long dist = dx * dx + dy * dy;

            if (dist < minDist)
            {
                minDist = dist;
                nearest = w;
            }
        }

        return nearest;
    }



    // Tìm đường đến map đích
    public void AutoMapTo(int mapId)
    {
        StopAutoMap();
        

        if (TileMap.mapID == mapId)
        {
            GameScr.info1.addInfo("Đã ở map đích!", 0);
            return;
        }

        BFS(mapId);

        if (routeEdge.Count == 0)
        {
            GameScr.info1.addInfo("Không tìm thấy đường đi!", 0);
            return;
        }

        GameScr.info1.addInfo(
            "Đã tìm thấy " + routeEdge.Count + " bước", 0);

        StartAutoMap(mapId);
    }

    // BFS
    private void BFS(int targetMapId)
    {
        routeEdge.Clear();

        int currentMapId = TileMap.mapID;

        Queue<int> queue = new Queue<int>();
        HashSet<int> visited = new HashSet<int>();
        Dictionary<int, int> parentMap = new Dictionary<int, int>();

        queue.Enqueue(currentMapId);
        visited.Add(currentMapId);

        while (queue.Count > 0)
        {
            int mapId = queue.Dequeue();

            if (mapId == targetMapId)
            {
                SetEdge(parentMap, mapId);
                return;
            }

            foreach (MapEdge edge in allEdges)
            {
                if (edge.currentMapId == mapId &&
                    visited.Add(edge.nextMapId))
                {
                    parentMap[edge.nextMapId] = mapId;
                    queue.Enqueue(edge.nextMapId);
                }
            }
        }
    }

    // Khôi phục đường đi từ BFS
    private void SetEdge(
        Dictionary<int, int> parentMap,
        int mapId)
    {
        routeEdge.Clear();

        while (parentMap.ContainsKey(mapId))
        {
            int parentMapId = parentMap[mapId];

            MapEdge edge = allEdges.Find(e =>
                e.currentMapId == parentMapId &&
                e.nextMapId == mapId);

            if (edge == null)
            {
                routeEdge.Clear();
                return;
            }

            routeEdge.Add(edge);
            mapId = parentMapId;
        }

        routeEdge.Reverse();
    }
}

// Lệnh chat automap19
[HarmonyPatch(typeof(GameScr), "onChatFromMe")]
public class AutoMapChatCommand
{
    private static AutoMap automap;
    [HarmonyPrefix]
    public static bool Prefix(GameScr __instance, string text, string to)
    {
        if (string.IsNullOrEmpty(text))
            return true;

        text = text.Trim();

        bool isToggleStoreCommand =
            string.Equals(text, "storemap", StringComparison.OrdinalIgnoreCase);
        bool isStartStoreCommand =
            string.Equals(text, "startstoremap", StringComparison.OrdinalIgnoreCase);
        bool isStopStoreCommand =
            string.Equals(text, "stopstoremap", StringComparison.OrdinalIgnoreCase);

        if (isToggleStoreCommand || isStartStoreCommand || isStopStoreCommand)
        {
            MapRouteStore.isStoreMap = isToggleStoreCommand
                ? !MapRouteStore.isStoreMap
                : isStartStoreCommand;

            if (!MapRouteStore.isStoreMap)
                NpcStoreChangeMap.Reset();

            GameScr.info1.addInfo(
                MapRouteStore.isStoreMap ? "Start Store Map" : "Stop Store Map", 0);
            ChatTextField.gI().isShow = false;
            return false;
        }

        if (!text.StartsWith("automap", StringComparison.OrdinalIgnoreCase))
            return true;

        string argument = text.Substring(7).Trim();

        if (!int.TryParse(argument, out int mapId))
        {
            GameScr.info1.addInfo("Sai cú pháp: automap19", 0);
            ChatTextField.gI().isShow = false;
            return false;
        }
        if(automap == null) automap = ModLoader.Instance.autoMap;

        automap.AutoMapTo(mapId);

        ChatTextField.gI().isShow = false;
        return false;
    }
}
