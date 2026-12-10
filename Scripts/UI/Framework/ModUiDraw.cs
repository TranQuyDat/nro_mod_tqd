using System;
using System.Collections.Generic;
using UnityEngine;

public static class ModUiDraw
{
    private const int CornerRadius = 6;

    public static void DrawLabel(
        mGraphics g, string text, int x, int y,
        int width, int height, int align)
    {
        if (string.IsNullOrEmpty(text) || width <= 0 || height <= 0)
            return;

        int textX;
        int anchor;
        if (align == 1)
        {
            textX = x + width - 4;
            anchor = 1;
        }
        else if (align == 2)
        {
            textX = x + width / 2;
            anchor = 2;
        }
        else
        {
            textX = x + 4;
            anchor = 0;
        }

        int textWidth = Math.max(1, width - 8);
        string[] lines = mFont.tahoma_7b_white.splitFontArray(text, textWidth);
        bool useSmallFont =
            lines.Length * mFont.tahoma_7b_white.getHeight() > height;
        int lineHeight = useSmallFont
            ? mFont.tahoma_7_whiteSmall.getHeight()
            : mFont.tahoma_7b_white.getHeight();
        if (useSmallFont)
            lines = mFont.tahoma_7_whiteSmall.splitFontArray(text, textWidth);

        int maxLines = Math.max(1, height / Math.max(1, lineHeight));
        if (lines.Length > maxLines)
        {
            string[] fittedLines = new string[maxLines];
            Array.Copy(lines, fittedLines, maxLines);
            fittedLines[maxLines - 1] = FitLine(
                fittedLines[maxLines - 1], textWidth, useSmallFont);
            lines = fittedLines;
        }

        int textY = y + Math.max(0, (height - lines.Length * lineHeight) / 2);
        for (int i = 0; i < lines.Length; i++)
        {
            if (useSmallFont)
            {
                mFont.tahoma_7_whiteSmall.drawString(
                    g, lines[i], textX, textY + i * lineHeight, anchor);
            }
            else
            {
                mFont.tahoma_7b_white.drawString(
                    g, lines[i], textX, textY + i * lineHeight, anchor);
            }
        }
    }

    private static string FitLine(string text, int width, bool useSmallFont)
    {
        string line = text;
        string fitted = line + "...";
        while (line.Length > 0 &&
               GetLineCount(fitted, width, useSmallFont) > 1)
        {
            line = line.Substring(0, line.Length - 1);
            fitted = line + "...";
        }
        return fitted;
    }

    private static int GetLineCount(string text, int width, bool useSmallFont)
    {
        return useSmallFont
            ? mFont.tahoma_7_whiteSmall.splitFontArray(text, width).Length
            : mFont.tahoma_7b_white.splitFontArray(text, width).Length;
    }

    public static void DrawButton(
        mGraphics g, string text, int x, int y, int width, int height,
        bool hovered, bool pressed, bool enabled, int normalColor)
    {
        int fill = !enabled ? 0x252A33 :
            pressed ? 0x26384A :
            hovered ? 0x526E88 : normalColor;
        int border = enabled && (hovered || pressed) ? 0x91B4D3 : 0x50545C;
        g.setColor(fill);
        g.fillRoundRect(x, y, width, height, CornerRadius, CornerRadius);
        g.setColor(border);
        g.drawRoundRect(x, y, width, height, CornerRadius, CornerRadius);
        DrawLabel(g, text, x + 3, y + 2, width - 6, height - 4, 2);
    }

    public static void DrawCheckBox(
        mGraphics g, string label, bool isChecked, int x, int y,
        int width, int height, bool hovered)
    {
        int boxSize = Math.min(16, Math.max(1, height - 4));
        int boxY = y + (height - boxSize) / 2;
        g.setColor(hovered ? 0x394B5E : 0x252A33);
        g.fillRoundRect(x, boxY, boxSize, boxSize, 3, 3);
        g.setColor(hovered ? 0x91B4D3 : 0x50545C);
        g.drawRoundRect(x, boxY, boxSize, boxSize, 3, 3);
        if (isChecked)
        {
            g.setColor(0x7CCB88);
            mFont.tahoma_7b_white.drawString(
                g, "X", x + boxSize / 2, boxY + 1, 2);
        }

        DrawLabel(
            g, label, x + boxSize + 6, y, width - boxSize - 6,
            height, 0);
    }

    public static void DrawToggle(
        mGraphics g, string label, bool value, int x, int y,
        int width, int height, bool hovered)
    {
        int fill = hovered ? 0x394B5E : 0x252A33;
        g.setColor(fill);
        g.fillRoundRect(x, y, width, height, CornerRadius, CornerRadius);
        g.setColor(hovered ? 0x91B4D3 : 0x50545C);
        g.drawRoundRect(x, y, width, height, CornerRadius, CornerRadius);

        DrawLabel(g, label, x + 4, y, width - 48, height, 0);
        g.setColor(value ? 0x7CCB88 : 0xC27070);
        mFont.tahoma_7b_white.drawString(
            g, value ? "ON" : "OFF", x + width - 6, y + (height - 12) / 2, 1);
    }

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
        if (contentHeight > height && height > 0)
        {
            int trackHeight = height;
            int thumbHeight = Math.min(
                trackHeight,
                Math.max(12, trackHeight * height / Math.max(1, contentHeight)));
            int maxScroll = Math.max(1, contentHeight - height);
            int thumbY = y + (trackHeight - thumbHeight) *
                (int)scrollY / maxScroll;
            g.setColor(0x252A33);
            g.fillRect(x + width - thickness, y, thickness, trackHeight);
            g.setColor(0x8293A4);
            g.fillRoundRect(
                x + width - thickness + 1, thumbY,
                thickness - 2, thumbHeight, 3, 3);
        }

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
