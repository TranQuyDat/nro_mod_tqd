using System;
using System.Collections.Generic;
using UnityEngine;

public static partial class ModUiDraw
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
}
