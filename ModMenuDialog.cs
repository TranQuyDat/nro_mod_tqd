using System;
using System.Collections.Generic;
using BepInEx;
using UnityEngine;

public class ModMenuDialog : Dialog
{
    private readonly List<ModMenuOption> options =
        new List<ModMenuOption>();

    private const int BarHeight = 72;
    private const int SidePadding = 12;
    private const int ItemGap = 8;
    private const int MaxButtonSize = 52;
    private const int CornerRadius = 10;
    private const int DragThreshold = 6;
    private const int LayoutMaxWidth = 340;
    private const int LayoutHeight = 150;
    private const int LayoutGap = 8;

    private const float EdgeResistance = 0.25f;
    private const float MaxOverscroll = 24f;
    private const float SpringSpeed = 12f;

    private float scrollX;
    private float scrollAtPress;
    private int pressX;

    private bool pressStartedInBar;
    private bool pressStartedInLayout;
    private bool dragging;
    private bool dragged;
    private bool ignoredPress;

    private ModMenuLayout layout;

    public void AddOption(ModMenuOption option)
    {
        if (option == null)
            throw new ArgumentNullException(nameof(option));

        options.Add(option);
    }

    public void ShowLayout(ModMenuLayout newLayout)
    {
        if (newLayout == null)
            throw new ArgumentNullException(nameof(newLayout));

        layout = newLayout;
    }

    public void HideLayout()
    {
        layout = null;
    }

    public override void paint(mGraphics g)
    {
        int barY = GameCanvas.h - BarHeight;
        int buttonSize = GetButtonSize();
        int listX = SidePadding;
        int listWidth = GetListWidth();
        int listY = barY + (BarHeight - buttonSize) / 2;
        int centeredOffset = GetCenteredOffset(listWidth, buttonSize);

        g.setColor(0x10131C);
        g.fillRect(0, barY, GameCanvas.w, BarHeight);

        g.setColor(0x3A4252);
        g.fillRect(0, barY, GameCanvas.w, 1);

        g.setClip(listX, barY, listWidth, BarHeight);

        for (int i = 0; i < options.Count; i++)
        {
            int buttonX = listX + centeredOffset
                + i * (buttonSize + ItemGap) - (int)scrollX;

            if (buttonX + buttonSize < listX ||
                buttonX > listX + listWidth)
            {
                continue;
            }

            g.setColor(0x405978);
            g.fillRoundRect(
                buttonX, listY, buttonSize, buttonSize,
                CornerRadius, CornerRadius);

            DrawLabel(
                g, options[i].GetDisplayLabel(),
                buttonX, listY, buttonSize);
        }

        g.setClip(0, 0, GameCanvas.w, GameCanvas.h);

        if (layout != null)
            DrawLayout(g);
    }

    public override void update()
    {
        if (!dragging)
        {
            float target = Mathf.Clamp(scrollX, 0f, GetMaxScroll());
            scrollX = Mathf.Lerp(
                scrollX, target, Time.deltaTime * SpringSpeed);

            if (Mathf.Abs(scrollX - target) < 0.25f)
                scrollX = target;
        }

        base.update();
    }

    public void PointerDown(int x, int y)
    {
        ignoredPress = false;
        pressStartedInLayout = layout != null && IsInsideLayout(x, y);

        if (layout != null && !pressStartedInLayout)
        {
            HideLayout();
            ignoredPress = true;
        }

        int barY = GameCanvas.h - BarHeight;

        pressX = x;
        scrollAtPress = scrollX;
        pressStartedInBar = IsInside(
            x, y, 0, barY, GameCanvas.w, BarHeight);

        dragging = pressStartedInBar && !pressStartedInLayout;
        dragged = false;
    }

    public void PointerMove(int x, int y)
    {
        if (!dragging)
            return;

        int delta = pressX - x;

        if (Math.abs(delta) > DragThreshold)
            dragged = true;

        float desired = scrollAtPress + delta;
        float maxScroll = GetMaxScroll();

        if (desired < 0f)
        {
            scrollX = -Mathf.Min(
                MaxOverscroll, -desired * EdgeResistance);
        }
        else if (desired > maxScroll)
        {
            scrollX = maxScroll + Mathf.Min(
                MaxOverscroll, (desired - maxScroll) * EdgeResistance);
        }
        else
        {
            scrollX = desired;
        }
    }

    public void PointerUp(int x, int y)
    {
        if (ignoredPress)
        {
            ResetPointerState();
            return;
        }

        if (pressStartedInLayout)
        {
            if (layout != null && IsInsideLayoutContent(x, y))
            {
                layout.PointerUp(
                    x - GetLayoutX() - 8,
                    y - GetLayoutY() - 8);
            }

            ResetPointerState();
            return;
        }

        int barY = GameCanvas.h - BarHeight;
        bool releasedInBar = IsInside(
            x, y, 0, barY, GameCanvas.w, BarHeight);

        if (!pressStartedInBar)
        {
            ResetPointerState();
            GameCanvas.endDlg();
            return;
        }

        if (!dragged && releasedInBar)
            SelectOptionAt(x, y);

        ResetPointerState();
    }

    private void SelectOptionAt(int x, int y)
    {
        int barY = GameCanvas.h - BarHeight;
        int buttonSize = GetButtonSize();
        int listX = SidePadding;
        int listWidth = GetListWidth();
        int listY = barY + (BarHeight - buttonSize) / 2;
        int centeredOffset = GetCenteredOffset(listWidth, buttonSize);

        if (!IsInside(x, y, listX, listY, listWidth, buttonSize))
            return;

        int contentX = x - listX - centeredOffset + (int)scrollX;
        int stride = buttonSize + ItemGap;
        int index = contentX / stride;
        int itemX = contentX % stride;

        if (itemX < 0 || itemX >= buttonSize ||
            index < 0 || index >= options.Count)
        {
            return;
        }

        options[index].Select(this);
    }

    private void DrawLayout(mGraphics g)
    {
        int x = GetLayoutX();
        int y = GetLayoutY();
        int width = GetLayoutWidth();
        int height = GetLayoutHeight();

        g.setColor(0x10131C);
        g.fillRoundRect(x, y, width, height, CornerRadius, CornerRadius);

        g.setColor(0x3A4252);
        g.drawRoundRect(x, y, width, height, CornerRadius, CornerRadius);

        int contentX = x + 8;
        int contentY = y + 8;
        int contentWidth = width - 16;
        int contentHeight = height - 16;

        g.setClip(contentX, contentY, contentWidth, contentHeight);
        layout.Draw(g, contentX, contentY, contentWidth, contentHeight);
        g.setClip(0, 0, GameCanvas.w, GameCanvas.h);
    }

    private static void DrawLabel(
        mGraphics g, string label, int x, int y, int buttonSize)
    {
        string[] lines = mFont.tahoma_7b_white.splitFontArray(
            label, Math.max(1, buttonSize - 6));

        int lineHeight = mFont.tahoma_7b_white.getHeight();
        int textY = y + (buttonSize - lines.Length * lineHeight) / 2;

        for (int i = 0; i < lines.Length; i++)
        {
            mFont.tahoma_7b_white.drawString(
                g, lines[i], x + buttonSize / 2,
                textY + i * lineHeight, 2);
        }
    }

    private static int GetButtonSize()
    {
        int size = (GetListWidth() - ItemGap * 3) / 4;
        return Math.max(1, Math.min(size, MaxButtonSize));
    }

    private static int GetListWidth()
    {
        return Math.max(1, GameCanvas.w - SidePadding * 2);
    }

    private float GetMaxScroll()
    {
        int size = GetButtonSize();
        int contentWidth = options.Count == 0
            ? 0
            : options.Count * (size + ItemGap) - ItemGap;

        return Math.max(0, contentWidth - GetListWidth());
    }

    private int GetCenteredOffset(int listWidth, int buttonSize)
    {
        int contentWidth = options.Count == 0
            ? 0
            : options.Count * (buttonSize + ItemGap) - ItemGap;

        return contentWidth >= listWidth
            ? 0
            : (listWidth - contentWidth) / 2;
    }

    private int GetLayoutX()
    {
        return (GameCanvas.w - GetLayoutWidth()) / 2;
    }

    private int GetLayoutY()
    {
        return GameCanvas.h - BarHeight - LayoutGap - GetLayoutHeight();
    }

    private int GetLayoutWidth()
    {
        return Math.min(LayoutMaxWidth, Math.max(1, GameCanvas.w - 24));
    }

    private int GetLayoutHeight()
    {
        return Math.min(
            LayoutHeight,
            Math.max(1, GameCanvas.h - BarHeight - LayoutGap));
    }

    private bool IsInsideLayout(int x, int y)
    {
        return IsInside(
            x, y, GetLayoutX(), GetLayoutY(),
            GetLayoutWidth(), GetLayoutHeight());
    }

    private bool IsInsideLayoutContent(int x, int y)
    {
        return IsInside(
            x, y, GetLayoutX() + 8, GetLayoutY() + 8,
            GetLayoutWidth() - 16, GetLayoutHeight() - 16);
    }

    private static bool IsInside(
        int x, int y, int rectX, int rectY, int width, int height)
    {
        return x >= rectX && x <= rectX + width &&
               y >= rectY && y <= rectY + height;
    }

    private void ResetPointerState()
    {
        dragging = false;
        dragged = false;
        pressStartedInBar = false;
        pressStartedInLayout = false;
        ignoredPress = false;
    }
}