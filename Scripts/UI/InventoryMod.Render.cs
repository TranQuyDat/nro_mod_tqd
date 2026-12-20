using UnityEngine;

internal static partial class InventoryMod
{
    private static void DrawSortButton(Panel panel, mGraphics graphics)
    {
        if (!IsActive(panel) || graphics == null)
            return;

        int buttonX = panel.xScroll + panel.wScroll - ButtonWidth - 4;
        int buttonY = GetSortButtonY(panel);

        graphics.setColor(11837316);
        graphics.fillRect(buttonX, buttonY, ButtonWidth, ButtonHeight);
        graphics.setColor(13524492);
        graphics.drawRect(buttonX, buttonY, ButtonWidth, ButtonHeight);
        mFont.tahoma_7b_white.drawString(
            graphics,
            "Sắp xếp",
            buttonX + ButtonWidth / 2,
            buttonY + 5,
            mFont.CENTER);
    }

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

        graphics.setClip(panel.xScroll, contentTop, panel.wScroll, contentHeight);
        graphics.setColor(9993045);
        graphics.fillRect(panel.xScroll, contentTop, panel.wScroll, contentHeight);

        DrawItems(graphics, panel, GetBody(), contentTop, false);

        graphics.setClip(panel.xScroll, bagGridTop, panel.wScroll, viewportHeight);
        int totalRows = (bag.Length + GridColumns - 1) / GridColumns;
        DrawItems(graphics, panel, bag, bagGridTop, true);
        ModUiDraw.DrawVerticalScrollBar(graphics,
            panel.xScroll + panel.wScroll - 4, bagGridTop, 4, viewportHeight,
            totalRows * cellSize, panel.cmy, true);
        graphics.setClip(0, 0, GameCanvas.w, GameCanvas.h);
        DrawSortButton(panel, graphics);
    }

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

            graphics.setColor(selected ? 16383818 : 15196114);
            graphics.fillRect(x + 1, y + 1, cellSize - 2, cellSize - 2);
            graphics.setColor(selected ? 9541120 : 9993045);
            graphics.drawRect(x + 1, y + 1, cellSize - 2, cellSize - 2);

            Item item = items[i];
            if (item == null || item.template == null)
                continue;

            SmallImage.drawSmallImage(
                graphics, item.template.iconID, x + cellSize / 2, y + cellSize / 2, 0, 3);
            DrawItemId(graphics, item, x + 2, y + 1);
            if (isBag && item.quantity > 1)
                DrawQuantity(graphics, item.quantity, x + cellSize - 2, y + cellSize - 10);
        }
    }

    private static void DrawItemId(mGraphics graphics, Item item, int x, int y)
    {
        int itemId = item.template.id;
        if (!ItemIdLabels.TryGetValue(itemId, out string id))
            ItemIdLabels[itemId] = id = "[" + itemId + "]";
        graphics.drawString(id, x + 1, y + 1, IdShadowStyle);
        graphics.drawString(id, x, y, IdTextStyle);
    }

    private static void DrawQuantity(mGraphics graphics, int quantity, int x, int y)
    {
        string text = quantity.ToString();
        mFont.tahoma_7_grey.drawString(graphics, text, x + 1, y + 1, mFont.RIGHT);
        mFont.tahoma_7_yellow.drawString(graphics, text, x, y, mFont.RIGHT);
    }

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
