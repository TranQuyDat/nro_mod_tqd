using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

internal static partial class InventoryMod
{
    private const int ButtonWidth = 52;
    private const int ButtonHeight = 20;
    private const int GridColumns = 6;

    private static readonly FieldInfo GridModeField =
        typeof(Panel).GetField("isnewInventory", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo PageField =
        typeof(Panel).GetField("newSelected", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo SelectedGridItemField =
        typeof(Panel).GetField("itemInvenNew", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo GridSelectionField =
        typeof(Panel).GetField("sellectInventory", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo PointerDownField =
        typeof(Panel).GetField("pointerIsDowning", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo WaitToPerformField =
        typeof(Panel).GetField("waitToPerform", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo NTableItemField =
        typeof(Panel).GetField("nTableItem", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly MethodInfo SetInventoryTabMethod =
        typeof(Panel).GetMethod("setTabInventory", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly MethodInfo FireInventoryMethod =
        typeof(Panel).GetMethod("doFireInventory", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly GUIStyle IdShadowStyle = CreateIdStyle(new Color(1f, 1f, 1f, 0.9f));
    private static readonly GUIStyle IdTextStyle = CreateIdStyle(new Color(0.16f, 0.12f, 0.08f, 1f));
    private static readonly Dictionary<int, string> ItemIdLabels = new Dictionary<int, string>();

    private static Panel activePanel;
    private static int originalScrollWidth;
    private static int originalPanelWidth;
    private static int originalXScroll;
    private static int originalTabWidth;
    private static int originalTabStart;
    private static int originalListLength;
    private static int originalItemHeight;
    private static int originalCmy;
    private static int originalCmtoY;
    private static int originalCmyLim;
    private static int originalNTableItem;
    private static bool originalGridMode;
    private static bool hasSelection;
    private static Panel hiddenPanel;
    private static bool hiddenPanelWasShown;
    private static bool pointerTracking;
    private static bool pointerDragged;
    private static int pointerStartY;
    private static int pointerStartScroll;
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
            originalScrollWidth = panel.wScroll;
            originalPanelWidth = panel.W;
            originalXScroll = panel.xScroll;
            originalTabWidth = panel.TAB_W;
            originalTabStart = panel.startTabPos;
            originalListLength = panel.currentListLength;
            originalItemHeight = panel.ITEM_HEIGHT;
            originalCmy = panel.cmy;
            originalCmtoY = panel.cmtoY;
            originalCmyLim = panel.cmyLim;
            originalNTableItem = NTableItemField == null ? 0 : (int)NTableItemField.GetValue(panel);
            originalGridMode = GetGridMode(panel);
            SetGridMode(panel, true);
            if (SetInventoryTabMethod != null)
                SetInventoryTabMethod.Invoke(panel, new object[] { true });
            if (PageField != null)
                PageField.SetValue(panel, 1);
        }

        panel.W = originalPanelWidth;
        panel.xScroll = originalXScroll;
        panel.wScroll = originalScrollWidth;
        panel.TAB_W = originalTabWidth;
        panel.startTabPos = originalTabStart;
        HideSecondaryPanel();
        UpdateScrollRange(panel);
        SyncSelection(panel);
    }
}
