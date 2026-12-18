internal static partial class InventoryMod
{
    private static Item[] GetBag()
    {
        Char character = Char.myCharz();
        return character == null ? null : character.arrItemBag;
    }

    private static int GetEquipmentIndex(Panel panel, int screenX, int screenY)
    {
        int cellWidth = panel.wScroll / GridColumns;
        int cellHeight = cellWidth;
        int column = (screenX - GetScreenX(panel, panel.xScroll)) / cellWidth;
        int row = (screenY - GetScreenY(panel, panel.yScroll + 21)) / cellHeight;
        if (column < 0 || column >= GridColumns || row < 0)
            return -1;
        return row * GridColumns + column;
    }

    private static int GetBagGridTop(Panel panel)
    {
        Char character = Char.myCharz();
        int equipmentCount = character == null || character.arrItemBody == null
            ? 0
            : character.arrItemBody.Length;
        int equipmentRows = (equipmentCount + GridColumns - 1) / GridColumns;
        return panel.yScroll + 21 + equipmentRows * (panel.wScroll / GridColumns) + 5;
    }

    private static int GetBagViewportHeight(Panel panel)
    {
        return System.Math.Max(1, panel.yScroll + panel.hScroll - GetBagGridTop(panel) - 4);
    }

    private static void UpdateScrollRange(Panel panel)
    {
        Item[] bag = GetBag();
        int bagCount = bag == null ? 0 : bag.Length;
        int cellHeight = panel.wScroll / GridColumns;
        int rows = (bagCount + GridColumns - 1) / GridColumns;
        int listLength = System.Math.Max(1, rows);
        int scrollLimit = System.Math.Max(0, rows * cellHeight - GetBagViewportHeight(panel));
        if (panel.ITEM_HEIGHT != cellHeight)
            panel.ITEM_HEIGHT = cellHeight;
        if (panel.currentListLength != listLength)
            panel.currentListLength = listLength;
        if (panel.cmyLim != scrollLimit)
            panel.cmyLim = scrollLimit;
        if (NTableItemField != null && (int)NTableItemField.GetValue(panel) != bagCount)
            NTableItemField.SetValue(panel, bagCount);

        if (panel.cmtoY < 0 || panel.cmtoY > panel.cmyLim)
            panel.cmtoY = System.Math.Max(0, System.Math.Min(panel.cmtoY, panel.cmyLim));
    }

    private static void HideSecondaryPanel()
    {
        Panel secondary = GameCanvas.panel2;
        if (secondary == null || secondary.type != 7)
            return;

        if (hiddenPanel != secondary)
        {
            RestoreSecondaryPanel();
            hiddenPanel = secondary;
            hiddenPanelWasShown = secondary.isShow;
        }

        secondary.isShow = false;
    }

    private static void RestoreSecondaryPanel()
    {
        if (hiddenPanel != null)
            hiddenPanel.isShow = hiddenPanelWasShown;
        hiddenPanel = null;
    }

    private static void ResetPointerTracking()
    {
        pointerTracking = false;
        pointerDragged = false;
        equipmentPointerDown = false;
        equipmentPointerDragged = false;
    }

    private static int GetScreenX(Panel panel, int x)
    {
        return x + panel.X - panel.cmx;
    }

    private static int GetScreenY(Panel panel, int y)
    {
        return y + panel.Y;
    }

    private static bool IsInsideItemDescription(Panel panel, int x, int y)
    {
        ChatPopup detail = panel.cp;
        return detail != null && detail.says != null &&
               Res.inRect(detail.cx, detail.cy, detail.sayWidth, detail.ch, x, y);
    }

    private static bool IsInEquipmentArea(Panel panel, int x, int y)
    {
        Char character = Char.myCharz();
        Item[] body = character == null ? null : character.arrItemBody;
        if (body == null)
            return false;

        int rows = (body.Length + GridColumns - 1) / GridColumns;
        int left = GetScreenX(panel, panel.xScroll);
        int top = GetScreenY(panel, panel.yScroll + 21);
        int height = rows * (panel.wScroll / GridColumns);
        return Res.inRect(left, top, panel.wScroll, height, x, y);
    }

    private static bool GetGridMode(Panel panel)
    {
        return GridModeField != null && (bool)GridModeField.GetValue(panel);
    }

    private static void SetGridMode(Panel panel, bool enabled)
    {
        if (GridModeField != null)
            GridModeField.SetValue(panel, enabled);
    }

    private static void SelectItem(Panel panel, int index, Item item, bool equipped)
    {
        if (GridSelectionField != null)
            GridSelectionField.SetValue(panel, index);
        if (PageField != null)
            PageField.SetValue(panel, equipped ? 0 : 1);
        if (SelectedGridItemField != null)
            SelectedGridItemField.SetValue(panel, item);
        int row = index / GridColumns;
        int itemTop = (equipped ? panel.yScroll + 21 : GetBagGridTop(panel)) +
                      row * (panel.wScroll / GridColumns) - panel.yScroll - (equipped ? 0 : panel.cmy);
        int menuRow = (itemTop + panel.ITEM_HEIGHT - 1) / panel.ITEM_HEIGHT;
        panel.selected = System.Math.Max(1, menuRow - 1);
        hasSelection = true;
        if (WaitToPerformField != null)
            WaitToPerformField.SetValue(panel, -1);
    }

    private static void ClearSelection(Panel panel, bool equipped, int slotIndex = -1)
    {
        if (PageField != null)
            PageField.SetValue(panel, equipped ? 0 : 1);
        if (SelectedGridItemField != null)
            SelectedGridItemField.SetValue(panel, null);

        if (equipped && slotIndex >= 0)
        {
            if (GridSelectionField != null)
                GridSelectionField.SetValue(panel, slotIndex);
            panel.selected = 1;
            hasSelection = true;
            if (WaitToPerformField != null)
                WaitToPerformField.SetValue(panel, -1);
            return;
        }

        panel.selected = 0;
        hasSelection = false;
    }

    private static void SyncSelection(Panel panel)
    {
        if (!IsActive(panel) || !hasSelection)
            return;

        int index = GridSelectionField == null ? 0 : (int)GridSelectionField.GetValue(panel);
        Item[] items;
        if (PageField != null && (int)PageField.GetValue(panel) == 0)
        {
            Char character = Char.myCharz();
            items = character == null ? null : character.arrItemBody;
        }
        else
        {
            items = GetBag();
        }

        if (SelectedGridItemField != null)
            SelectedGridItemField.SetValue(panel,
                items != null && index >= 0 && index < items.Length ? items[index] : null);
    }

    private static void ResetPointer(Panel panel)
    {
        if (PointerDownField != null)
            PointerDownField.SetValue(panel, false);
    }

    private static void RestoreLayout(Panel panel)
    {
        if (panel == null || panel != activePanel)
            return;

        panel.wScroll = originalScrollWidth;
        panel.W = originalPanelWidth;
        panel.xScroll = originalXScroll;
        panel.TAB_W = originalTabWidth;
        panel.startTabPos = originalTabStart;
        SetGridMode(panel, originalGridMode);
        panel.currentListLength = originalListLength;
        panel.ITEM_HEIGHT = originalItemHeight;
        panel.cmy = originalCmy;
        panel.cmtoY = originalCmtoY;
        panel.cmyLim = originalCmyLim;
        if (NTableItemField != null)
            NTableItemField.SetValue(panel, originalNTableItem);
        RestoreSecondaryPanel();
        ResetPointerTracking();
        activePanel = null;
    }
}
