using System.Collections.Generic;
using UnityEngine;

public partial class AutoMap
{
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
        return GameScr.isLoadAllData &&
               !GameCanvas.isLoading &&
               !Char.isLoadingMap &&
               !Char.ischangingMap &&
               GameCanvas.waitingTimeChangeMap < mSystem.currentTimeMillis();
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
        Stop();
        ShowInfo(message);
    }

    private static void ShowInfo(string message)
    {
        GameScr.info1.addInfo(message, 0);
    }
}
