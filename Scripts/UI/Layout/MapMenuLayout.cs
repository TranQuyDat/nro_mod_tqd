using System.Collections.Generic;
using UnityEngine;

public sealed partial class MapMenuLayout : ModMenuLayout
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
}
