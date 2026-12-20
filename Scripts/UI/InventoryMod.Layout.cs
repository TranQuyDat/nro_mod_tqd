internal static partial class InventoryMod
{
    private const int SelectionNone = -1;

    internal static int CurrentSelectedIndex { get; private set; } = SelectionNone;
    internal static bool CurrentSelectedIsBag { get; private set; }
    internal static Item CurrentSelectedItem { get; private set; }

    internal static bool IsCellSelected(bool isBag, int index)
    {
        return CurrentSelectedItem != null &&
               CurrentSelectedIsBag == isBag &&
               CurrentSelectedIndex == index;
    }

    private static Item[] GetBag()
    {
        Char character = Char.myCharz();
        return character == null ? null : character.arrItemBag;
    }

    private static Item[] GetBody()
    {
        Char character = Char.myCharz();
        return character == null ? null : character.arrItemBody;
    }

    private static int GetCellSize(Panel panel)
    {
        return System.Math.Max(1, panel.wScroll / GridColumns);
    }

    private static int GetEquipmentIndex(Panel panel, int screenX, int screenY)
    {
        int cellSize = GetCellSize(panel);
        int column = (screenX - GetScreenX(panel, panel.xScroll)) / cellSize;
        int row = (screenY - GetScreenY(panel, panel.yScroll + 21)) / cellSize;
        if (column < 0 || column >= GridColumns || row < 0)
            return SelectionNone;
        return row * GridColumns + column;
    }

    private static int GetBagGridTop(Panel panel)
    {
        Item[] body = GetBody();
        int bodyCount = body == null ? 0 : body.Length;
        int bodyRows = (bodyCount + GridColumns - 1) / GridColumns;
        return panel.yScroll + 21 + bodyRows * GetCellSize(panel) + 5;
    }

    private static int GetBagViewportHeight(Panel panel)
    {
        return System.Math.Max(1, panel.yScroll + panel.hScroll - GetBagGridTop(panel) - 4);
    }

    private static int GetSortButtonY(Panel panel)
    {
        return panel.yScroll + 1;
    }

    private static void UpdateScrollRange(Panel panel)
    {
        Item[] bag = GetBag();
        int bagCount = bag == null ? 0 : bag.Length;
        int cellSize = GetCellSize(panel);
        int rows = (bagCount + GridColumns - 1) / GridColumns;
        int scrollLimit = System.Math.Max(0, rows * cellSize - GetBagViewportHeight(panel));

        if (panel.ITEM_HEIGHT != cellSize)
            panel.ITEM_HEIGHT = cellSize;
        if (panel.currentListLength != System.Math.Max(1, rows))
            panel.currentListLength = System.Math.Max(1, rows);
        if (panel.cmyLim != scrollLimit)
            panel.cmyLim = scrollLimit;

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

    private static bool IsDescriptionOpen(Panel panel)
    {
        return panel != null && panel.cp != null && panel.cp.says != null;
    }

    private static bool IsInsideItemDescription(Panel panel, int x, int y)
    {
        ChatPopup detail = panel.cp;
        return IsDescriptionOpen(panel) &&
               Res.inRect(detail.cx, detail.cy, detail.sayWidth, detail.ch, x, y);
    }

    private static bool IsInEquipmentArea(Panel panel, int x, int y)
    {
        Item[] body = GetBody();
        if (body == null)
            return false;

        int cellSize = GetCellSize(panel);
        int rows = (body.Length + GridColumns - 1) / GridColumns;
        int left = GetScreenX(panel, panel.xScroll);
        int top = GetScreenY(panel, panel.yScroll + 21);
        return Res.inRect(left, top, panel.wScroll, rows * cellSize, x, y);
    }

    private static void SetCurrentSelection(Panel panel, int index, bool isBag, Item item)
    {
        if (panel == null || item == null)
            return;

        CurrentSelectedIndex = index;
        CurrentSelectedIsBag = isBag;
        CurrentSelectedItem = item;

        // Quy đổi về đúng hệ tọa độ trang 20 ô gốc của Panel.cs (isnewInventory = false)
        int bodyLength = GetBody()?.Length ?? 0;
        int globalSlot = isBag ? (bodyLength + item.indexUI) : index;

        panel.newSelected = globalSlot / 20;
        panel.selected = (globalSlot % 20) + 1;
        panel.waitToPerform = -1;
    }

    private static void ClearCurrentSelection(Panel panel)
    {
        CurrentSelectedIndex = SelectionNone;
        CurrentSelectedIsBag = false;
        CurrentSelectedItem = null;

        if (panel == null)
            return;

        panel.selected = -1;
        panel.newSelected = 0;
        panel.waitToPerform = -1;
    }

    private static void ConsumePointer(Panel panel)
    {
        GameCanvas.isPointerJustRelease = false;
        GameCanvas.isPointerDown = false;
        GameCanvas.isPointerClick = false;
        GameCanvas.isPointerMove = false;
        panel.cmtoY = panel.cmy;
        panel.pointerIsDowning = false;
        ResetPointerTracking();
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

        // KHÔNG ghi đè lại ITEM_HEIGHT, currentListLength, cmy, cmtoY, cmyLim ở đây
        // vì setTabSkill() / setTabTask() / setTabClans() của game đã tự đặt giá trị chuẩn cho tab mới!

        ClearCurrentSelection(panel);
        RestoreSecondaryPanel();
        ResetPointerTracking();
        activePanel = null;
    }


}
