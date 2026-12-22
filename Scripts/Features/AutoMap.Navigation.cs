using System;
using UnityEngine;

public partial class AutoMap
{
    private void stepMap(int mapId)
    {
        if (route.Count == 0)
        {
            if (mapId == targetMapId)
            {
                Stop();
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
        switch (CurrentState)
        {
            case AutoMapState.Ready:
                if (!Teleport(targetX, y))
                    return;
                CurrentState = AutoMapState.Acting;
                nextActionTime = Time.realtimeSinceStartup + 1f;
                return;
            case AutoMapState.WaitingForMap:
                return;
            case AutoMapState.Acting:
                if (Time.realtimeSinceStartup < nextActionTime)
                    return;
                break;
            default:
                return;
        }

        long dx = (long)character.cx - targetX;
        long dy = (long)character.cy - y;
        if (dx * dx + dy * dy > 900)
        {
            if (Teleport(targetX, y))
            {
                CurrentState = AutoMapState.Acting;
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
        CurrentState = AutoMapState.WaitingForMap;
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

        switch (CurrentState)
        {
            case AutoMapState.Ready:
                Npc npc = GameScr.findNPCInMap((short)npcId);
                if (npc == null)
                {
                    StopWithError("Không tìm thấy NPC " + npcId + ".");
                    return;
                }
                if (!Teleport(npc.cx, npc.cy - 3))
                    return;
                Service.gI().openMenu((short)npcId);
                CurrentState = AutoMapState.Acting;
                nextActionTime = Time.realtimeSinceStartup + 1f;
                return;
            case AutoMapState.WaitingForMap:
                return;
            case AutoMapState.Acting:
                if (Time.realtimeSinceStartup < nextActionTime)
                    return;
                break;
            default:
                return;
        }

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
        CurrentState = AutoMapState.WaitingForMap;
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
}
