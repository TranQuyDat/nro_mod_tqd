using System;
using System.Collections.Generic;

public sealed partial class MapMenuLayout
{
    private void BuildMapButtons()
    {
        mapList.contents.Clear();
        int usableWidth = Math.max(1, layoutWidth - ScrollBarWidth - 2);
        const int columns = 3;
        int cellWidth = Math.max(
            1, (usableWidth - CellGapX * (columns - 1)) / columns);
        int itemCount = GetRegionMapCount(selectedRegionIndex, mapCount);

        for (int itemIndex = 0; itemIndex < itemCount; itemIndex++)
        {
            int mapId = GetRegionMapIdAt(
                selectedRegionIndex, itemIndex, mapCount);
            if (mapId < 0)
                continue;

            int row = itemIndex / columns;
            int column = itemIndex % columns;
            int selectedMapId = mapId;
            string label = GetMapLabel(mapId);
            UiBtn button = new UiBtn(
                label, () => SelectMap(selectedMapId))
            {
                X = column * (cellWidth + CellGapX),
                Y = row * (CellHeight + CellGapY),
                Width = cellWidth,
                Height = CellHeight,
                NormalColor = completedMapIds.Contains(mapId)
                    ? 0x34495E
                    : 0x343942
            };
            mapList.Add(button);
        }

        if (itemCount == 0)
        {
            mapList.Add(new UiLabel("Danh sách map chưa được tải.")
            {
                X = 8,
                Y = 8,
                Width = usableWidth - 16,
                Height = 24
            });
        }

        builtRegionIndex = selectedRegionIndex;
    }

    private string GetMapLabel(int mapId)
    {
        string name = mapNames != null &&
                      mapId >= 0 &&
                      mapId < mapNames.Length &&
                      !string.IsNullOrEmpty(mapNames[mapId])
            ? mapNames[mapId]
            : "Map " + mapId;
        return mapId + "\n" + name;
    }

    private bool UpdateCompletedMapCache()
    {
        List<MapEdge> edges = MapRouteStore.Edges;
        int edgeCount = edges == null ? 0 : edges.Count;
        int edgeRevision = MapRouteStore.EdgeRevision;
        if (edgeRevision == cachedEdgeRevision &&
            edgeCount == cachedEdgeCount)
        {
            return false;
        }

        completedMapIds.Clear();
        if (edges != null)
        {
            foreach (MapEdge edge in edges)
            {
                if (edge == null)
                    continue;

                completedMapIds.Add(edge.currentMapId);
                completedMapIds.Add(edge.nextMapId);
            }
        }

        cachedEdgeRevision = edgeRevision;
        cachedEdgeCount = edgeCount;
        return true;
    }

    private int GetRegionMapCount(int regionIndex, int availableMapCount)
    {
        if (regionIndex < RegionMapIds.Length)
        {
            int count = 0;
            foreach (int mapId in RegionMapIds[regionIndex])
            {
                if (mapId < availableMapCount)
                    count++;
            }
            return count;
        }

        int otherCount = 0;
        foreach (int mapId in OtherPriorityMapIds)
        {
            if (mapId < availableMapCount)
                otherCount++;
        }

        for (int mapId = 0; mapId < availableMapCount; mapId++)
        {
            if (!IsInNamedRegion(mapId) &&
                !IsInOtherPriorityRegion(mapId))
            {
                otherCount++;
            }
        }
        return otherCount;
    }

    private int GetRegionMapIdAt(
        int regionIndex, int itemIndex, int availableMapCount)
    {
        if (regionIndex < RegionMapIds.Length)
        {
            int visibleIndex = 0;
            foreach (int mapId in RegionMapIds[regionIndex])
            {
                if (mapId >= availableMapCount)
                    continue;
                if (visibleIndex++ == itemIndex)
                    return mapId;
            }
            return -1;
        }

        int otherIndex = 0;
        foreach (int mapId in OtherPriorityMapIds)
        {
            if (mapId >= availableMapCount)
                continue;
            if (otherIndex++ == itemIndex)
                return mapId;
        }

        for (int mapId = 0; mapId < availableMapCount; mapId++)
        {
            if (IsInNamedRegion(mapId) ||
                IsInOtherPriorityRegion(mapId))
            {
                continue;
            }
            if (otherIndex++ == itemIndex)
                return mapId;
        }
        return -1;
    }

    private bool IsInNamedRegion(int mapId)
    {
        foreach (int[] regionMapIds in RegionMapIds)
        {
            foreach (int knownMapId in regionMapIds)
            {
                if (knownMapId == mapId)
                    return true;
            }
        }
        return false;
    }

    private bool IsInOtherPriorityRegion(int mapId)
    {
        for (int i = 0; i < OtherPriorityMapIds.Length; i++)
        {
            if (OtherPriorityMapIds[i] == mapId)
                return true;
        }
        return false;
    }

    private void SelectMap(int mapId)
    {
        SoundMn.gI().buttonClick();
        bool completed = completedMapIds.Contains(mapId);
        string name = mapNames != null &&
                      mapId >= 0 &&
                      mapId < mapNames.Length &&
                      !string.IsNullOrEmpty(mapNames[mapId])
            ? mapNames[mapId]
            : "Map " + mapId;

        ModEntry loader = ModEntry.Instance;
        if (loader == null || loader.autoMap == null)
        {
            GameScr.info1.addInfo("AutoMap chưa sẵn sàng.", 0);
            return;
        }

        if (TileMap.mapID == mapId)
        {
            loader.autoMap.Start(mapId);
            GameScr.info1.addInfo(
                "Đã ở map (" + mapId + ") " + name + ".", 0);
            return;
        }

        bool routeStarted = loader.autoMap.Start(mapId);
        if (routeStarted)
        {
            GameScr.info1.addInfo(
                "Đang di chuyển tới (" + mapId + ") " + name, 0);
        }
        else if (!completed)
        {
            GameScr.info1.addInfo(
                "(" + mapId + ") " + name +
                " chưa hoàn thành, chưa có dữ liệu tuyến.", 0);
        }
        else
        {
            GameScr.info1.addInfo(
                "Không tìm thấy đường tới (" + mapId + ") " + name + ".", 0);
        }
    }
}
