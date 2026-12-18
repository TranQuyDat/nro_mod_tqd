using UnityEngine;

public sealed partial class ModMenuBar
{
    public bool PointerDown(int x, int y)
    {
        if (!ContainsScreenPoint(x, y))
            return false;

        if (IsCloseButton(x, y))
        {
            closePressed = true;
            return true;
        }

        pressX = x;
        scrollAtPress = scrollX;
        dragging = true;
        dragged = false;
        return true;
    }

    public void PointerMove(int x)
    {
        if (!dragging || closePressed)
            return;

        int delta = pressX - x;
        if (System.Math.Abs(delta) > DragThreshold)
            dragged = true;

        float desired = scrollAtPress + delta;
        float maxScroll = GetMaxScroll();

        if (desired < 0f)
            scrollX = -Mathf.Min(MaxOverscroll, -desired * EdgeResistance);
        else if (desired > maxScroll)
            scrollX = maxScroll + Mathf.Min(MaxOverscroll, (desired - maxScroll) * EdgeResistance);
        else
            scrollX = desired;
    }

    public void PointerUp(int x, int y, ModMenuDialog owner)
    {
        if (closePressed)
        {
            bool clickedClose = IsCloseButton(x, y);
            ResetPointer();
            if (clickedClose)
            {
                SoundMn.gI().buttonClick();
                owner?.CloseMenu();
            }
            return;
        }

        if (dragging && !dragged && ContainsScreenPoint(x, y))
            SelectOptionAt(x, y, owner);

        ResetPointer();
    }

    public void Paint(mGraphics g)
    {
        int barY = GameCanvas.h - Height;
        int buttonSize = GetButtonSize();
        int listX = SidePadding;
        int listWidth = GetListWidth();
        int listY = barY + (Height - buttonSize) / 2;
        int centeredOffset = GetCenteredOffset(listWidth, buttonSize);

        g.setColor(0x10131C);
        g.fillRect(0, barY, GameCanvas.w, Height);

        g.setColor(0x3A4252);
        g.fillRect(0, barY, GameCanvas.w, 1);

        g.setClip(listX, barY, listWidth, Height);

        for (int i = 0; i < options.Count; i++)
        {
            int buttonX = listX + centeredOffset + i * (buttonSize + ItemGap) - (int)scrollX;
            if (buttonX + buttonSize < listX || buttonX > listX + listWidth)
                continue;

            g.setColor(0x405978);
            g.fillRoundRect(buttonX, listY, buttonSize, buttonSize, CornerRadius, CornerRadius);
            DrawLabel(g, options[i].GetDisplayLabel(), buttonX, listY, buttonSize);
        }

        g.setClip(0, 0, GameCanvas.w, GameCanvas.h);
        ModUiDraw.DrawButton(
            g, "Đóng", GetCloseButtonX(),
            barY + (Height - CloseButtonHeight) / 2,
            CloseButtonWidth, CloseButtonHeight,
            closeHovered, closePressed, true, 0x713C3C);
    }

    private void SelectOptionAt(int x, int y, ModMenuDialog owner)
    {
        int buttonSize = GetButtonSize();
        int listX = SidePadding;
        int listWidth = GetListWidth();
        int listY = GameCanvas.h - Height + (Height - buttonSize) / 2;
        int centeredOffset = GetCenteredOffset(listWidth, buttonSize);

        if (x < listX || x > listX + listWidth || y < listY || y > listY + buttonSize)
            return;

        int contentX = x - listX - centeredOffset + (int)scrollX;
        int stride = buttonSize + ItemGap;
        int index = contentX / stride;
        int itemX = contentX % stride;

        if (itemX < 0 || itemX >= buttonSize || index < 0 || index >= options.Count)
            return;

        options[index].Select(owner);
    }

    private static void DrawLabel(mGraphics g, string label, int x, int y, int buttonSize)
    {
        string[] lines = mFont.tahoma_7b_white.splitFontArray(label, Math.max(1, buttonSize - 6));
        int lineHeight = mFont.tahoma_7b_white.getHeight();
        int textY = y + (buttonSize - lines.Length * lineHeight) / 2;

        for (int i = 0; i < lines.Length; i++)
        {
            mFont.tahoma_7b_white.drawString(g, lines[i], x + buttonSize / 2, textY + i * lineHeight, 2);
        }
    }

    private static int GetButtonSize()
    {
        int size = (GetListWidth() - ItemGap * 3) / 4;
        return Math.max(1, Math.min(size, MaxButtonSize));
    }

    private static int GetListWidth()
    {
        return Math.max(
            1,
            GameCanvas.w - SidePadding * 2 -
            CloseButtonGap - CloseButtonWidth);
    }

    private static int GetCloseButtonX()
    {
        return GameCanvas.w - SidePadding - CloseButtonWidth;
    }

    private bool IsCloseButton(int x, int y)
    {
        int barY = GameCanvas.h - Height;
        int closeY = barY + (Height - CloseButtonHeight) / 2;
        int closeX = GetCloseButtonX();
        return x >= closeX && x <= closeX + CloseButtonWidth &&
               y >= closeY && y <= closeY + CloseButtonHeight;
    }

    private float GetMaxScroll()
    {
        int size = GetButtonSize();
        int contentWidth = options.Count == 0 ? 0 : options.Count * (size + ItemGap) - ItemGap;
        return Math.max(0, contentWidth - GetListWidth());
    }

    private int GetCenteredOffset(int listWidth, int buttonSize)
    {
        int contentWidth = options.Count == 0 ? 0 : options.Count * (buttonSize + ItemGap) - ItemGap;
        return contentWidth >= listWidth ? 0 : (listWidth - contentWidth) / 2;
    }
}
