using System.Collections.Generic;
using UnityEngine;

internal static partial class InventoryMod
{
    // Kích thước nút "Sắp xếp" và số cột của lưới vật phẩm
    private const int ButtonWidth = 52;
    private const int ButtonHeight = 20;
    private const int GridColumns = 6;

    // Style và bộ nhớ đệm (cache) chuỗi "[ID]" giúp vẽ ID item mượt, tránh tạo rác bộ nhớ mỗi frame
    private static readonly GUIStyle IdShadowStyle = CreateIdStyle(new Color(1f, 1f, 1f, 0.9f));
    private static readonly GUIStyle IdTextStyle = CreateIdStyle(new Color(0.16f, 0.12f, 0.08f, 1f));
    private static readonly Dictionary<int, string> ItemIdLabels = new Dictionary<int, string>();

    // Quản lý Panel chính đang bật mod và tạm ẩn Panel phụ (panel2) để tránh đè giao diện
    private static Panel activePanel;
    private static Panel hiddenPanel;
    private static bool hiddenPanelWasShown;

    // Theo dõi thao tác nhấn/vuốt trên lưới Hành trang (phân biệt giữa cuộn danh sách và click chọn đồ)
    private static bool pointerTracking;
    private static bool pointerDragged;
    private static int pointerStartY;
    private static int pointerStartScroll;

    // Theo dõi thao tác nhấn/kéo trên vùng Trang bị đang mặc (chặn kéo nhầm làm trôi thanh cuộn túi đồ)
    private static bool equipmentPointerDown;
    private static bool equipmentPointerDragged;
    private static int equipmentPointerStartX;
    private static int equipmentPointerStartY;



    internal static void ApplyLayout(Panel panel)
    {
        if (panel == null)
            return;

        bool useGrid = panel == GameCanvas.panel && panel.isShow &&
                       panel.type == 0 && panel.currentTabIndex == 1;
        if (!useGrid)
        {
            RestoreLayout(panel);
            return;
        }

        if (activePanel != panel)
        {
            RestoreLayout(activePanel);
            activePanel = panel;

            // Giữ nguyên chế độ chuẩn isnewInventory = false để mọi nút (2000..2005) hoạt động đúng 100%
            panel.isnewInventory = false;
            ClearCurrentSelection(panel);
        }
        HideSecondaryPanel();
        UpdateScrollRange(panel);
    }
}
