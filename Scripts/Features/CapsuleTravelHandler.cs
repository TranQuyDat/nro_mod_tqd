using System;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;

internal sealed class CapsuleTravelHandler
{
    private enum State { NotStarted, OpeningMenu, WaitingForMap, Completed }

    private const int StandardCapsuleId = 193;
    private const int VipCapsuleId = 194;
    private const float WaitTimeout = 10f;

    private State state;
    private float timeoutAt;

    public bool IsPending => state == State.OpeningMenu || state == State.WaitingForMap;
    public bool IsWaitingForMap => state == State.WaitingForMap;

    public bool Process(
        int targetMapId,
        Func<int, int, List<MapEdge>, bool> findRoute)
    {
        switch (state)
        {
            case State.NotStarted:
                return OpenCapsuleMenu();
            case State.OpeningMenu:
                return SelectNearestDestination(targetMapId, findRoute);
            case State.WaitingForMap:
                return WaitForMap();
            default:
                return false;
        }
    }

    public void Complete()
    {
        state = State.Completed;
    }

    public void Reset()
    {
        if (state == State.OpeningMenu)
            CloseCapsuleMenu();
        state = State.NotStarted;
        timeoutAt = 0f;
    }

    private bool OpenCapsuleMenu()
    {
        int itemId = FindCapsuleItemId();
        if (itemId < 0)
        {
            state = State.Completed;
            return false;
        }

        state = State.OpeningMenu;
        timeoutAt = Time.realtimeSinceStartup + WaitTimeout;
        Service.gI().useItem(0, 1, -1, (short)itemId);
        return true;
    }

    private bool SelectNearestDestination(
        int targetMapId,
        Func<int, int, List<MapEdge>, bool> findRoute)
    {
        if (Time.realtimeSinceStartup >= timeoutAt)
        {
            Complete();
            return false;
        }

        Panel panel = GameCanvas.panel;
        if (panel == null || !panel.isShow || panel.type != 14 ||
            panel.mapNames == null || TileMap.mapNames == null)
        {
            return true;
        }

        int selectedIndex = FindNearestDestination(panel.mapNames, targetMapId, findRoute);
        if (selectedIndex < 0)
        {
            CloseCapsuleMenu();
            Complete();
            return false;
        }

        CloseCapsuleMenu();
        state = State.WaitingForMap;
        timeoutAt = Time.realtimeSinceStartup + WaitTimeout;
        Service.gI().requestMapSelect(selectedIndex);
        return true;
    }

    private bool WaitForMap()
    {
        if (Time.realtimeSinceStartup < timeoutAt)
            return true;

        Complete();
        return false;
    }

    private static int FindNearestDestination(
        string[] destinations,
        int targetMapId,
        Func<int, int, List<MapEdge>, bool> findRoute)
    {
        int bestIndex = -1;

        List<MapEdge> candidateRoute = new List<MapEdge>();
        findRoute(TileMap.mapID, targetMapId, candidateRoute);
        int bestDistance = candidateRoute.Count;

        if (bestDistance <= 3)
            return -1;

        for (int index = 0; index < destinations.Length; index++)
        {
            string destinationName = destinations[index];
            if (string.IsNullOrEmpty(destinationName))
                continue;

            for (int mapId = 0; mapId < TileMap.mapNames.Length; mapId++)
            {
                if (mapId == TileMap.mapID ||
                    !string.Equals(destinationName, TileMap.mapNames[mapId],
                        StringComparison.OrdinalIgnoreCase) ||
                    !findRoute(mapId, targetMapId, candidateRoute))
                {
                    continue;
                }

                if (candidateRoute.Count < bestDistance)
                {
                    bestDistance = candidateRoute.Count;
                    bestIndex = index;
                }
            }
        }

        return bestIndex ;
    }

    private static int FindCapsuleItemId()
    {
        Char character = Char.myCharz();
        Item[] bag = character == null ? null : character.arrItemBag;
        if (bag == null)
            return -1;

        bool hasStandardCapsule = false;
        for (int i = 0; i < bag.Length; i++)
        {
            Item item = bag[i];
            if (item == null || item.quantity <= 0 || item.template == null)
                continue;
            if (item.template.id == VipCapsuleId)
                return VipCapsuleId;
            if (item.template.id == StandardCapsuleId)
                hasStandardCapsule = true;
        }

        return hasStandardCapsule ? StandardCapsuleId : -1;
    }

    private static void CloseCapsuleMenu()
    {
        Panel panel = GameCanvas.panel;
        if (panel != null && panel.type == 14 && panel.isShow)
            panel.hide();
    }
}
