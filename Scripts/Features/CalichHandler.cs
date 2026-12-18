using System;
using System.Collections.Generic;

internal sealed class CalichHandler
{
    internal const int CalichNpcId = 38;
    private static readonly int[] CalichMapIds = { 27, 28, 29 };

    private readonly List<MapEdge> pausedRoute = new List<MapEdge>();
    private int mapIndex;
    private int currentCandidateMapId = -1;

    public bool IsActive { get; private set; }

    public static bool IsCalichEdge(MapEdge edge)
    {
        return edge != null && edge.type == 1 && edge.npcId == CalichNpcId;
    }

    public bool Process(
        List<MapEdge> route,
        int mapId,
        Func<int, int, List<MapEdge>, bool> findRoute,
        Action onNotFound)
    {
        if (!IsActive)
        {
            if (route.Count == 0 || !IsCalichEdge(route[0]))
            {
                return false;
            }

            pausedRoute.Clear();
            pausedRoute.AddRange(route);
            route.Clear();
            mapIndex = 0;
            IsActive = true;
        }

        if (GameScr.findNPCInMap((short)CalichNpcId) != null)
        {
            route.Clear();
            route.AddRange(pausedRoute);
            if (route.Count > 0)
            {
                MapEdge edge = route[0];
                route[0] = new MapEdge
                {
                    currentMapId = mapId,
                    nextMapId = edge.nextMapId,
                    type = edge.type,
                    x = edge.x,
                    y = edge.y,
                    npcId = edge.npcId,
                    selectIndices = new List<int>(edge.selectIndices)
                };
            }
            Reset();
            return false;
        }

        if (route.Count > 0)
            return true;

        if (currentCandidateMapId >= 0)
        {
            if (currentCandidateMapId == mapId)
            {
                currentCandidateMapId = -1;
            }
            else
            {
                List<MapEdge> retryRoute = new List<MapEdge>();
                if (findRoute(mapId, currentCandidateMapId, retryRoute) &&
                    retryRoute.Count > 0)
                {
                    route.AddRange(retryRoute);
                    return true;
                }

                currentCandidateMapId = -1;
            }
        }

        int nearestMapIndex = -1;
        List<MapEdge> nearestRoute = null;
        while (mapIndex < CalichMapIds.Length && CalichMapIds[mapIndex] == mapId)
            mapIndex++;

        for (int i = mapIndex; i < CalichMapIds.Length; i++)
        {
            int candidateMapId = CalichMapIds[i];

            List<MapEdge> searchRoute = new List<MapEdge>();
            if (!findRoute(mapId, candidateMapId, searchRoute))
                continue;

            if (nearestRoute == null || searchRoute.Count < nearestRoute.Count)
            {
                nearestMapIndex = i;
                nearestRoute = searchRoute;
            }
        }

        if (nearestMapIndex >= 0)
        {
            int nearestMapId = CalichMapIds[nearestMapIndex];
            CalichMapIds[nearestMapIndex] = CalichMapIds[mapIndex];
            CalichMapIds[mapIndex] = nearestMapId;
            currentCandidateMapId = CalichMapIds[mapIndex++];
            route.AddRange(nearestRoute);
            return true;
        }

        Reset();
        onNotFound();
        return true;
    }

    public void Reset()
    {
        IsActive = false;
        mapIndex = 0;
        Array.Sort(CalichMapIds);
        currentCandidateMapId = -1;
        pausedRoute.Clear();
    }
}
