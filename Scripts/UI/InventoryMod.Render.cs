using UnityEngine;

internal static partial class InventoryMod
{
    private static GUIStyle IdShadowStyle;
    private static GUIStyle IdTextStyle;


    // Vẽ nút "Sắp xếp" ở góc trên cùng bên phải của khung Hành trang
    private static void DrawSortButton(Panel panel, mGraphics graphics)
    {
        if (!IsActive(panel) || graphics == null)
            return;

        int buttonX = panel.xScroll + panel.wScroll - ButtonWidth - 4;
        int buttonY = GetSortButtonY(panel);

        // Vẽ nền và viền khung nút bấm
        graphics.setColor(11837316);
        graphics.fillRect(buttonX, buttonY, ButtonWidth, ButtonHeight);
        graphics.setColor(13524492);
        graphics.drawRect(buttonX, buttonY, ButtonWidth, ButtonHeight);

        // Vẽ chữ "Sắp xếp" căn giữa nút
        mFont.tahoma_7b_white.drawString(
            graphics,
            "Sắp xếp",
            buttonX + ButtonWidth / 2,
            buttonY + 5,
            mFont.CENTER);
    }

    // Hàm vẽ chính toàn bộ giao diện Hành trang (gồm lưới Trang bị mặc, lưới Túi đồ, thanh cuộn và nút Sắp xếp)
    internal static void DrawInventory(Panel panel, mGraphics graphics)
    {
        if (!IsActive(panel) || graphics == null)
            return;

        Item[] bag = GetBag();
        if (bag == null)
            return;

        int contentTop = panel.yScroll + 21;
        int bagGridTop = GetBagGridTop(panel);
        int cellSize = GetCellSize(panel);
        int viewportHeight = GetBagViewportHeight(panel);
        int contentHeight = bagGridTop + viewportHeight - contentTop;

        // Cắt vùng vẽ (clip) và tô màu nền cho toàn bộ khu vực nội dung Hành trang
        graphics.setClip(panel.xScroll, contentTop, panel.wScroll, contentHeight);
        graphics.setColor(9993045);
        graphics.fillRect(panel.xScroll, contentTop, panel.wScroll, contentHeight);

        // 1. Vẽ lưới Trang bị đang mặc trên người (Body) ở phần trên
        DrawItems(graphics, panel, GetBody(), contentTop, false);

        // 2. Giới hạn vùng vẽ (clip) riêng cho lưới Túi đồ (Bag) để các hàng cuộn lên/xuống không tràn ra ngoài
        graphics.setClip(panel.xScroll, bagGridTop, panel.wScroll, viewportHeight);
        int totalRows = (bag.Length + GridColumns - 1) / GridColumns;
        DrawItems(graphics, panel, bag, bagGridTop, true);

        // 3. Vẽ thanh cuộn dọc bên mép phải của lưới Túi đồ
        ModUiDraw.DrawVerticalScrollBar(graphics,
            panel.xScroll + panel.wScroll - 4, bagGridTop, 4, viewportHeight,
            totalRows * cellSize, panel.cmy, true);

        // 4. Trả lại vùng vẽ toàn màn hình để vẽ nút "Sắp xếp" nằm phía trên không bị cắt clip
        graphics.setClip(0, 0, GameCanvas.w, GameCanvas.h);
        DrawSortButton(panel, graphics);
    }
 
    // Vẽ danh sách các ô vật phẩm theo dạng lưới (GridColumns cột), hỗ trợ tô sáng ô đang chọn, icon, ID và số lượng
    private static void DrawItems(mGraphics graphics, Panel panel, Item[] items, int top, bool isBag)
    {
        if (items == null)
            return;

        int cellSize = GetCellSize(panel);
        for (int i = 0; i < items.Length; i++)
        {
            int x = panel.xScroll + (i % GridColumns) * cellSize;
            int y = top + (i / GridColumns) * cellSize - (isBag ? panel.cmy : 0);
            bool selected = IsCellSelected(isBag, i);

            // Vẽ nền ô và viền ô (đổi sang màu vàng sáng nếu ô đang được chọn)
            graphics.setColor(selected ? 16383818 : 15196114);
            graphics.fillRect(x + 1, y + 1, cellSize - 2, cellSize - 2);
            graphics.setColor(selected ? 9541120 : 9993045);
            graphics.drawRect(x + 1, y + 1, cellSize - 2, cellSize - 2);

            Item item = items[i];
            if (item == null || item.template == null)
                continue;

            // Vẽ biểu tượng (icon) vật phẩm căn giữa ô
            SmallImage.drawSmallImage(
                graphics, item.template.iconID, x + cellSize / 2, y + cellSize / 2, 0, 3);

            // Vẽ mã [ID] vật phẩm ở góc trên bên trái ô
            DrawItemId(graphics, item, x + 2, y + 1);

            // Vẽ số lượng vật phẩm ở góc dưới bên phải ô (nếu lớn hơn 1)
            if (isBag && item.quantity > 1)
                DrawQuantity(graphics, item.quantity, x + cellSize - 2, y + cellSize - 10);
        }
    }

    // Vẽ chuỗi "[ID]" của vật phẩm kèm bóng đổ nhẹ để dễ nhìn trên mọi nền icon
    private static void DrawItemId(mGraphics graphics, Item item, int x, int y)
    {

        if (IdShadowStyle == null) IdShadowStyle = CreateIdStyle(new Color(1f, 1f, 1f, 0.9f));
        if (IdTextStyle == null) IdTextStyle = CreateIdStyle(new Color(0.16f, 0.12f, 0.08f, 1f));
        int itemId = item.template.id;
        if (!ItemIdLabels.TryGetValue(itemId, out string id))
            ItemIdLabels[itemId] = id = "[" + itemId + "]";
        graphics.drawString(id, x + 1, y + 1, IdShadowStyle);
        graphics.drawString(id, x, y, IdTextStyle);
    }

    // Vẽ số lượng vật phẩm xếp chồng (màu vàng có viền bóng xám) ở góc dưới bên phải ô
    private static void DrawQuantity(mGraphics graphics, int quantity, int x, int y)
    {
        string text = quantity.ToString();
        mFont.tahoma_7_grey.drawString(graphics, text, x + 1, y + 1, mFont.RIGHT);
        mFont.tahoma_7_yellow.drawString(graphics, text, x, y, mFont.RIGHT);
    }

    // Khởi tạo GUIStyle chuẩn cho chữ hiển thị [ID] vật phẩm
    private static GUIStyle CreateIdStyle(Color color)
    {
        GUIStyle style = new GUIStyle();
        style.fontSize = 10;
        style.normal.textColor = color;
        style.alignment = TextAnchor.UpperLeft;
        style.padding = new RectOffset(0, 0, 0, 0);
        style.margin = new RectOffset(0, 0, 0, 0);
        style.wordWrap = false;
        return style;
    }
}
