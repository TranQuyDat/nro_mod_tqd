using System;
using System.Collections.Generic;
using UnityEngine;

public static partial class ModUiDraw
{
    public static void DrawTextBox(
        mGraphics g, string text, string placeholder, int x, int y,
        int width, int height, bool hovered, bool focused)
    {
        DrawInputFrame(g, x, y, width, height, hovered, focused);
        string value = string.IsNullOrEmpty(text) ? placeholder : text;
        int color = string.IsNullOrEmpty(text) ? 0x8B929B : 0xFFFFFF;
        g.setColor(color);
        DrawLabel(g, value, x + 2, y + 1, width - 4, height - 2, 0);
    }

    public static void DrawAreaBox(
        mGraphics g, string text, string placeholder, int x, int y,
        int width, int height, bool hovered, bool focused)
    {
        DrawInputFrame(g, x, y, width, height, hovered, focused);
        string value = string.IsNullOrEmpty(text) ? placeholder : text;
        string[] lines = mFont.tahoma_7_whiteSmall.splitFontArray(
            value, Math.max(1, width - 8));
        int lineHeight = mFont.tahoma_7_whiteSmall.getHeight();
        int color = string.IsNullOrEmpty(text) ? 0x8B929B : 0xFFFFFF;
        g.setColor(color);
        int maxLines = Math.max(1, (height - 8) / Math.max(1, lineHeight));
        for (int i = 0; i < lines.Length && i < maxLines; i++)
        {
            mFont.tahoma_7_whiteSmall.drawString(
                g, lines[i], x + 4, y + 4 + i * lineHeight, 0);
        }
    }

    public static void DrawComboBox(
        mGraphics g, string selected, IList<string> items,
        int selectedIndex, bool expanded, int x, int y,
        int width, int height, bool hovered)
    {
        DrawInputFrame(g, x, y, width, height, hovered, false);
        DrawLabel(g, selected, x + 2, y, width - 24, height, 0);
        mFont.tahoma_7b_white.drawString(
            g, expanded ? "^" : "v", x + width - 8,
            y + (height - 12) / 2, 1);

        if (!expanded || items == null)
            return;

        for (int i = 0; i < items.Count; i++)
        {
            int itemY = y + height + i * height;
            g.setColor(i == selectedIndex ? 0x426B91 : 0x252A33);
            g.fillRect(x, itemY, width, height);
            g.setColor(0x50545C);
            g.drawRect(x, itemY, width, height);
            DrawLabel(g, items[i], x + 2, itemY, width - 4, height, 0);
        }
    }

    public static void DrawLayoutBox(
        mGraphics g, int x, int y, int width, int height, Color color)
    {
        g.setColor(ToRgb(color));
        g.fillRect(x, y, width, height);
        g.setColor(0x3A4252);
        g.drawRect(x, y, width, height);
    }

    public static void DrawScrollBars(
        mGraphics g, int x, int y, int width, int height,
        int contentWidth, int contentHeight, float scrollX, float scrollY)
    {
        const int thickness = 6;
        DrawVerticalScrollBar(
            g, x + width - thickness, y, thickness, height, contentHeight, scrollY, false);

        if (contentWidth > width && width > 0)
        {
            int trackWidth = width;
            int thumbWidth = Math.min(
                trackWidth,
                Math.max(12, trackWidth * width / Math.max(1, contentWidth)));
            int maxScroll = Math.max(1, contentWidth - width);
            int thumbX = x + (trackWidth - thumbWidth) *
                (int)scrollX / maxScroll;
            g.setColor(0x252A33);
            g.fillRect(x, y + height - thickness, trackWidth, thickness);
            g.setColor(0x8293A4);
            g.fillRoundRect(
                thumbX, y + height - thickness + 1,
                thumbWidth, thickness - 2, 3, 3);
        }
    }

    public static void DrawVerticalScrollBar(
        mGraphics g, int x, int y, int width, int height,
        int contentHeight, float scrollY, bool alwaysVisible)
    {
        if (g == null || width <= 0 || height <= 0 ||
            (!alwaysVisible && contentHeight <= height))
            return;

        int maxScroll = Math.max(0, contentHeight - height);
        int thumbHeight = Math.min(height,
            Math.max(12, height * height / Math.max(height, contentHeight)));
        int thumbY = y;
        int overscroll = 0;
        if (scrollY < 0)
        {
            overscroll = (int)-scrollY;
        }
        else if (scrollY > maxScroll)
        {
            overscroll = (int)scrollY - maxScroll;
            thumbY = y + height - thumbHeight;
        }
        else if (maxScroll > 0)
        {
            thumbY += (height - thumbHeight) * (int)scrollY / maxScroll;
        }

        if (overscroll > 0)
        {
            thumbHeight = Math.max(10, thumbHeight - overscroll / 2);
            if (scrollY > maxScroll)
                thumbY = y + height - thumbHeight;
        }

        g.setColor(0x252A33);
        g.fillRect(x, y, width, height);
        g.setColor(0x8293A4);
        g.fillRoundRect(x + 1, thumbY, Math.max(1, width - 2), thumbHeight, 3, 3);
    }

    private static void DrawInputFrame(
        mGraphics g, int x, int y, int width, int height,
        bool hovered, bool focused)
    {
        g.setColor(focused ? 0x26384A : hovered ? 0x394B5E : 0x252A33);
        g.fillRoundRect(x, y, width, height, 4, 4);
        g.setColor(focused ? 0x91B4D3 : 0x50545C);
        g.drawRoundRect(x, y, width, height, 4, 4);
    }

    private static int ToRgb(Color color)
    {
        Color32 color32 = color;
        return (color32.r << 16) | (color32.g << 8) | color32.b;
    }
}
