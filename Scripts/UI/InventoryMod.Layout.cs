internal static partial class InventoryMod
{
    private const int SelectionNone = -1;

    // Lưu trạng thái ô vật phẩm đang được người chơi chọn để vẽ khung sáng và mở menu chức năng
    internal static int CurrentSelectedIndex { get; private set; } = SelectionNone;
    internal static bool CurrentSelectedIsBag { get; private set; }
    internal static Item CurrentSelectedItem { get; private set; }

    // Kiểm tra xem ô thứ [index] thuộc vùng Bag hay Body có đang được chọn hay không
    internal static bool IsCellSelected(bool isBag, int index)
    {
        return CurrentSelectedItem != null &&
               CurrentSelectedIsBag == isBag &&
               CurrentSelectedIndex == index;
    }

    // Lấy mảng vật phẩm trong Hành trang (Túi đồ) của nhân vật
    private static Item[] GetBag()
    {
        Char character = Char.myCharz();
        return character == null ? null : character.arrItemBag;
    }

    // Lấy mảng Trang bị đang mặc trên người của nhân vật
    private static Item[] GetBody()
    {
        Char character = Char.myCharz();
        return character == null ? null : character.arrItemBody;
    }

    // Tính kích thước chiều rộng/cao của mỗi ô vuông trong lưới (chia đều theo số cột GridColumns)
    private static int GetCellSize(Panel panel)
    {
        return System.Math.Max(1, panel.wScroll / GridColumns);
    }

    // Quy đổi tọa độ click chuột (screenX, screenY) sang chỉ số ô Trang bị đang mặc (Body)
    private static int GetEquipmentIndex(Panel panel, int screenX, int screenY)
    {
        int cellSize = GetCellSize(panel);
        int column = (screenX - GetScreenX(panel, panel.xScroll)) / cellSize;
        int row = (screenY - GetScreenY(panel, panel.yScroll + 21)) / cellSize;
        if (column < 0 || column >= GridColumns || row < 0)
            return SelectionNone;
        return row * GridColumns + column;
    }

    // Tính tọa độ Y bắt đầu của lưới Túi đồ (nằm ngay bên dưới lưới Trang bị đang mặc)
    private static int GetBagGridTop(Panel panel)
    {
        Item[] body = GetBody();
        int bodyCount = body == null ? 0 : body.Length;
        int bodyRows = (bodyCount + GridColumns - 1) / GridColumns;
        return panel.yScroll + 21 + bodyRows * GetCellSize(panel) + 5;
    }

    // Tính chiều cao vùng hiển thị (viewport) của lưới Túi đồ
    private static int GetBagViewportHeight(Panel panel)
    {
        return System.Math.Max(1, panel.yScroll + panel.hScroll - GetBagGridTop(panel) - 4);
    }

    // Tọa độ Y của nút "Sắp xếp" (nằm ở khoảng trống góc trên bên phải phía trên lưới đồ mặc)
    private static int GetSortButtonY(Panel panel)
    {
        return panel.yScroll + 1;
    }

    // Cập nhật giới hạn thanh cuộn dọc (cmyLim) dựa trên tổng số hàng vật phẩm trong túi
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

    // Tạm ẩn bảng phụ bên phải (panel2 - bảng trang bị gốc) khi mở Hành trang mod để tránh đè hình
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

    // Khôi phục lại trạng thái hiển thị ban đầu của bảng phụ (panel2) khi rời tab Hành trang
    private static void RestoreSecondaryPanel()
    {
        if (hiddenPanel != null)
            hiddenPanel.isShow = hiddenPanelWasShown;
        hiddenPanel = null;
    }

    // Reset toàn bộ cờ theo dõi thao tác kéo/vuốt chuột của mod
    private static void ResetPointerTracking()
    {
        pointerTracking = false;
        pointerDragged = false;
        equipmentPointerDown = false;
        equipmentPointerDragged = false;
    }

    // Chuyển tọa độ X nội bộ trong Panel sang tọa độ thực tế trên màn hình (có tính trượt ngang cmx)
    private static int GetScreenX(Panel panel, int x)
    {
        return x + panel.X - panel.cmx;
    }

    // Chuyển tọa độ Y nội bộ trong Panel sang tọa độ thực tế trên màn hình
    private static int GetScreenY(Panel panel, int y)
    {
        return y + panel.Y;
    }

    // Kiểm tra xem bảng thông tin chi tiết vật phẩm (ChatPopup) có đang mở hay không
    private static bool IsDescriptionOpen(Panel panel)
    {
        return panel != null && panel.cp != null && panel.cp.says != null;
    }

    // Kiểm tra xem điểm click (x, y) có nằm bên trong bảng thông tin chi tiết vật phẩm hay không
    private static bool IsInsideItemDescription(Panel panel, int x, int y)
    {
        ChatPopup detail = panel.cp;
        return IsDescriptionOpen(panel) &&
               Res.inRect(detail.cx, detail.cy, detail.sayWidth, detail.ch, x, y);
    }

    // Kiểm tra xem điểm chạm (x, y) có nằm trong vùng lưới Trang bị đang mặc (Body) hay không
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

    // Ghi nhận vật phẩm đang chọn và đồng bộ chỉ số (selected, newSelected) về đúng chuẩn của Panel gốc
    private static void SetCurrentSelection(Panel panel, int index, bool isBag, Item item)
    {
        if (panel == null || item == null)
            return;

        CurrentSelectedIndex = index;
        CurrentSelectedIsBag = isBag;
        CurrentSelectedItem = item;

        // Quy đổi về đúng hệ tọa độ chia trang 20 ô gốc của Panel.cs (isnewInventory = false)
        int bodyLength = GetBody()?.Length ?? 0;
        int globalSlot = isBag ? (bodyLength + item.indexUI) : index;

        panel.newSelected = globalSlot / 20;
        panel.selected = (globalSlot % 20) + 1;
        panel.waitToPerform = -1;
    }

    // Hủy chọn vật phẩm hiện tại và đưa trạng thái chọn của Panel về mặc định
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

    // Nuốt trọn sự kiện chuột của GameCanvas và khóa đứng thanh cuộn sau khi xử lý xong thao tác click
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

    // Dọn dẹp trạng thái mod khi người chơi chuyển sang tab khác hoặc đóng Panel
    private static void RestoreLayout(Panel panel)
    {
        if (panel == null || panel != activePanel)
            return;

        // Không ghi đè ITEM_HEIGHT / cmy để giữ nguyên thông số chuẩn mà tab mới (Skill, Task, Clan...) vừa thiết lập
        ClearCurrentSelection(panel);
        RestoreSecondaryPanel();
        ResetPointerTracking();
        activePanel = null;
    }
}
