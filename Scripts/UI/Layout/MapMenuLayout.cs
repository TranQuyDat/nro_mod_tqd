using System.Collections.Generic;
using UnityEngine;

public sealed class MapMenuLayout : ModMenuLayout
{
    private const int TabHeight = 24;
    private const int TabGap = 3;
    private const int ListTop = 29;
    private const int CellHeight = 40;
    private const int CellGapX = 12;
    private const int CellGapY = 12;
    private const int ScrollBarWidth = 8;
    private const int KnownMapCount = 111;
    private const int SelectedRegionColor = 0x426B91;
    private const int NormalRegionColor = 0x343942;

    private static readonly string[] RegionNames =
    {
        "td", "xd", "nm", "fz", "tl", "cold", "khác"
    };

    private static readonly int[][] RegionMapIds =
    {
        // td
        new[] { 21, 0, 1, 2, 3, 4, 5, 6, 47, 46, 45, 48, 49, 50, 24,
            42, 27, 28, 29, 30, 39 },
        // xd
        new[] { 23, 14, 15, 16, 17, 18, 20, 19, 35, 36, 37, 38, 26, 44,
            52, 41 },
        // nm
        new[] { 22, 7, 8, 9, 10, 11, 12, 13, 31, 32, 33, 34, 25, 43, 40 },
        // fz
        new[] { 68, 69, 70, 71, 72, 64, 65, 63, 66, 67, 73, 74, 75, 76,
            77, 78, 81, 82, 83, 79, 80 },
        // tl
        new[] { 102, 92, 93, 94, 96, 97, 98, 99, 100, 103, 104, 95, 101 },
        // cold
        new[] { 105, 106, 107, 108, 109, 110 },
        // khác (thêm mapID của Siêu thị vào đây, ví dụ: new[] { 84, ... })
        new[] { 84 }
    };
    private static readonly int[] OtherPriorityMapIds =
    {
        105, 106, 107, 108, 109, 110,
        53, 54, 55, 56, 57, 58, 59, 60, 61, 62,
        84, 85, 86, 87, 88, 89, 90, 91
    };

    private readonly UiLayout tabs = new UiLayout();
    private readonly UiLayout mapList = new UiLayout();
    private readonly List<UiBtn> regionButtons = new List<UiBtn>();
    private readonly HashSet<int> completedMapIds = new HashSet<int>();

    private string[] mapNames;
    private int mapCount;
    private int layoutWidth = -1;
    private int selectedRegionIndex;
    private int builtRegionIndex = -1;
    private int cachedEdgeRevision = -1;
    private int cachedEdgeCount = -1;

    public MapMenuLayout()
    {
        tabs.BackgroundColor = Color.clear;
        tabs.showHorizontalScroll = false;
        tabs.showVerticalScroll = false;

        mapList.BackgroundColor = Color.clear;
        mapList.showHorizontalScroll = false;
        mapList.showVerticalScroll = true;
        mapList.ScrollSpeed = 35f;

        root.Add(tabs);
        root.Add(mapList);
    }

    public override void Draw(mGraphics g, int x, int y, int width, int height)
    {
        string[] currentMapNames = TileMap.mapNames;
        mapCount = currentMapNames == null ||
                   currentMapNames.Length < KnownMapCount
            ? KnownMapCount
            : currentMapNames.Length;

        bool widthChanged = layoutWidth != width;
        bool mapNamesChanged = !ReferenceEquals(mapNames, currentMapNames);
        bool routeChanged = UpdateCompletedMapCache();
        layoutWidth = width;
        mapNames = currentMapNames;

        if (widthChanged || regionButtons.Count == 0)
            BuildRegionButtons();

        if (widthChanged || mapNamesChanged || routeChanged ||
            builtRegionIndex != selectedRegionIndex)
        {
            BuildMapButtons();
        }

        int listHeight = Math.max(1, height - ListTop);
        tabs.Init(
            Color.clear,
            new Vector2(width, TabHeight),
            Vector2.zero);
        mapList.Init(
            Color.clear,
            new Vector2(width, listHeight),
            new Vector2(0, ListTop));

        base.Draw(g, x, y, width, height);
    }

    private void BuildRegionButtons()
    {
        tabs.contents.Clear();
        regionButtons.Clear();

        int gapWidth = TabGap * (RegionNames.Length - 1);
        int tabWidth = Math.max(1, (layoutWidth - gapWidth) / RegionNames.Length);
        for (int i = 0; i < RegionNames.Length; i++)
        {
            int regionIndex = i;
            int x = i * (tabWidth + TabGap);
            int width = i == RegionNames.Length - 1
                ? layoutWidth - x
                : tabWidth;
                
            UiBtn button = new UiBtn(
                GetRegionLabel(i),
                () => SelectRegion(regionIndex))
            {
                X = x,
                Y = 0,
                Width = Math.max(1, width),
                Height = TabHeight,
                NormalColor = regionIndex == selectedRegionIndex
                    ? SelectedRegionColor
                    : NormalRegionColor
            };
            regionButtons.Add(button);
            tabs.Add(button);
        }
    }

    private string GetRegionLabel(int regionIndex)
    {
        return RegionNames[regionIndex];
    }

    private void SelectRegion(int regionIndex)
    {
        if (regionIndex < 0 || regionIndex >= RegionNames.Length ||
            selectedRegionIndex == regionIndex)
        {
            return;
        }

        selectedRegionIndex = regionIndex;
        mapList.ScrollY = 0f;
        for (int i = 0; i < regionButtons.Count; i++)
        {
            regionButtons[i].NormalColor = i == selectedRegionIndex
                ? SelectedRegionColor
                : NormalRegionColor;
        }
        BuildMapButtons();
    }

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

        ModLoader loader = ModLoader.Instance;
        if (loader == null || loader.autoMap == null)
        {
            GameScr.info1.addInfo("AutoMap chưa sẵn sàng.", 0);
            return;
        }

        if (TileMap.mapID == mapId)
        {
            loader.autoMap.AutoMapTo(mapId);
            GameScr.info1.addInfo(
                "Đã ở map (" + mapId + ") " + name + ".", 0);
            return;
        }

        bool routeStarted = loader.autoMap.AutoMapTo(mapId);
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
