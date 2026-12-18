using System;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class ModMenuBar
{
    public const int Height = 72;
    private const int SidePadding = 12;
    private const int ItemGap = 8;
    private const int MaxButtonSize = 52;
    private const int CloseButtonWidth = 52;
    private const int CloseButtonHeight = 36;
    private const int CloseButtonGap = 8;
    private const int CornerRadius = 10;
    private const int DragThreshold = 6;
    private const float EdgeResistance = 0.25f;
    private const float MaxOverscroll = 24f;
    private const float SpringSpeed = 12f;

    private readonly List<ModMenuOption> options = new List<ModMenuOption>();
    private float scrollX;
    private float scrollAtPress;
    private int pressX;
    private bool dragging;
    private bool dragged;
    private bool closePressed;
    private bool closeHovered;

    public bool IsDragging => dragging;

    public void AddOption(ModMenuOption option)
    {
        if (option == null)
            throw new ArgumentNullException(nameof(option));

        options.Add(option);
    }

    public void UpdateSpring()
    {
        if (dragging)
            return;

        float target = Mathf.Clamp(scrollX, 0f, GetMaxScroll());
        scrollX = Mathf.Lerp(scrollX, target, Time.unscaledDeltaTime * SpringSpeed);
        if (System.Math.Abs(scrollX - target) < 0.25f)
            scrollX = target;
    }

    public void ResetPointer()
    {
        dragging = false;
        dragged = false;
        closePressed = false;
    }

    public void UpdateHover(int x, int y)
    {
        closeHovered = IsCloseButton(x, y);
    }

    public bool ContainsScreenPoint(int x, int y)
    {
        int barY = GameCanvas.h - Height;
        return x >= 0 && x <= GameCanvas.w && y >= barY && y <= barY + Height;
    }

    public bool ContainsGuiPoint(Vector2 guiMouse, float zoom)
    {
        int pointerX = (int)(guiMouse.x / zoom);
        int pointerY = (int)(guiMouse.y / zoom);
        int buttonSize = GetButtonSize();
        int listWidth = GetListWidth();
        int listY = GameCanvas.h - Height + (Height - buttonSize) / 2;
        int centeredOffset = GetCenteredOffset(listWidth, buttonSize);

        for (int i = 0; i < options.Count; i++)
        {
            int buttonX = SidePadding + centeredOffset + i * (buttonSize + ItemGap) - (int)scrollX;
            if (pointerX >= buttonX && pointerX <= buttonX + buttonSize &&
                pointerY >= listY && pointerY <= listY + buttonSize)
            {
                return true;
            }
        }

        return dragging || IsCloseButton(pointerX, pointerY);
    }
}
