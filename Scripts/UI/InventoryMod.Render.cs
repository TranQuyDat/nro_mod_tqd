using UnityEngine;

internal static partial class InventoryMod
{
    private static void DrawSortButton(Panel panel, mGraphics graphics)
    {
        if (!IsActive(panel) || graphics == null)
            return;

        int buttonX = panel.xScroll + panel.wScroll - ButtonWidth - 4;
        const int buttonY = 80;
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
        int cellWidth = panel.wScroll / GridColumns;
        int cellHeight = cellWidth;
        int viewportHeight = GetBagViewportHeight(panel);
        int contentHeight = bagGridTop + viewportHeight - contentTop;

        graphics.setClip(panel.xScroll, contentTop, panel.wScroll, contentHeight);
        graphics.setColor(9993045);
        graphics.fillRect(panel.xScroll, contentTop, panel.wScroll, contentHeight);

        Char character = Char.myCharz();
        DrawItems(graphics, panel, character == null ? null : character.arrItemBody,
            contentTop, false);

        graphics.setClip(panel.xScroll, bagGridTop, panel.wScroll, viewportHeight);
        int totalRows = (bag.Length + GridColumns - 1) / GridColumns;
        DrawItems(graphics, panel, bag, bagGridTop, true);
        ModUiDraw.DrawVerticalScrollBar(graphics,
            panel.xScroll + panel.wScroll - 4, bagGridTop, 4, viewportHeight,
            totalRows * cellHeight, panel.cmy, true);
        SyncSelection(panel);
        graphics.setClip(0, 0, GameCanvas.w, GameCanvas.h);
        DrawSortButton(panel, graphics);
    }

    private static void DrawItems(mGraphics graphics, Panel panel, Item[] items, int top, bool bag)
    {
        if (items == null)
            return;

        int cellWidth = panel.wScroll / GridColumns;
        int page = bag ? 1 : 0;
        int selection = GridSelectionField == null ? 0 : (int)GridSelectionField.GetValue(panel);
        bool drawSelection = hasSelection && (PageField == null || (int)PageField.GetValue(panel) == page);
        for (int i = 0; i < items.Length; i++)
        {
            int x = panel.xScroll + (i % GridColumns) * cellWidth;
            int y = top + (i / GridColumns) * cellWidth - (bag ? panel.cmy : 0);
            bool selected = drawSelection && selection == i;
            graphics.setColor(selected ? 16383818 : 15196114);
            graphics.fillRect(x + 1, y + 1, cellWidth - 2, cellWidth - 2);
            graphics.setColor(selected ? 9541120 : 9993045);
            graphics.drawRect(x + 1, y + 1, cellWidth - 2, cellWidth - 2);
            Item item = items[i];
            if (item == null || item.template == null)
                continue;

            SmallImage.drawSmallImage(
                graphics, item.template.iconID, x + cellWidth / 2, y + cellWidth / 2, 0, 3);
            DrawItemId(graphics, item, x + 2, y + 1);
            if (bag && item.quantity > 1)
                DrawQuantity(graphics, item.quantity, x + cellWidth - 2, y + cellWidth - 10);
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
