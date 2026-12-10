using System;
using UnityEngine;

public sealed class ModMenuLayoutHost
{
    private const int LayoutGap = 8;
    private const int HeaderHeight = 22;
    private const int CornerRadius = 10;

    private ModMenuLayout current;
    private bool pressInside;

    public bool HasLayout => current != null;
    public bool IsInteracting => current != null && pressInside;
    public bool HasFocusedTextInput =>
        current != null && current.HasFocusedTextInput;

    public Rect GetScreenRect()
    {
        int width = Math.min(Math.max(1, GameCanvas.w / 2), Math.max(1, GameCanvas.w - 24));
        int maxHeight = Math.max(1, GameCanvas.h * 7 / 10);
        int availableHeight = Math.max(
            1, GameCanvas.h - ModMenuBar.Height - LayoutGap);
        int height = Math.min(maxHeight, availableHeight);
        int x = (GameCanvas.w - width) / 2;
        int y = GameCanvas.h - ModMenuBar.Height - LayoutGap - height;
        return new Rect(x, y, width, height);
    }

    public void SetLayout(ModMenuLayout layout)
    {
        if (layout == null)
            throw new ArgumentNullException(nameof(layout));

        current = layout;
    }

    public void Clear()
    {
        if (current != null && pressInside)
            current.PointerUp(-1, -1);

        current = null;
        ResetPointer();
    }

    public void ResetPointer()
    {
        pressInside = false;
    }

    public void UpdateHover(int x, int y)
    {
        if (current == null)
            return;

        current.Update();
        ToLocalPoint(x, y, out int lx, out int ly);
        current.PointerHover(lx, ly);
    }

    public bool KeyInput(KeyCode key, char ch)
    {
        return current != null && current.KeyInput(key, ch);
    }

    public void Scroll(Vector2 guiMouse, float zoom, float deltaY)
    {
        if (current == null)
            return;

        int sx = (int)(guiMouse.x / zoom);
        int sy = (int)(guiMouse.y / zoom) + mGraphics.addYWhenOpenKeyBoard;
        ToLocalPoint(sx, sy, out int lx, out int ly);
        current.PointerScroll(lx, ly, deltaY);
    }

    public bool PointerDown(int x, int y)
    {
        if (current == null)
            return false;

        Rect r = GetScreenRect();
        if (x >= r.x && x <= r.x + r.width && y >= r.y && y <= r.y + r.height)
        {
            pressInside = true;
            ToLocalPoint(x, y, out int lx, out int ly);
            current.PointerDown(lx, ly);
            return true;
        }

        return false;
    }

    public bool PointerMove(int x, int y)
    {
        if (current == null)
            return false;

        if (pressInside)
        {
            ToLocalPoint(x, y, out int lx, out int ly);
            current.PointerMove(lx, ly);
            return true;
        }

        return false;
    }

    public bool PointerUp(int x, int y)
    {
        if (current == null)
            return false;

        if (pressInside)
        {
            ToLocalPoint(x, y, out int lx, out int ly);
            current.PointerUp(lx, ly);
            pressInside = false;
            return true;
        }

        return false;
    }

    public void Paint(mGraphics g)
    {
        if (current == null)
            return;

        Rect r = GetScreenRect();
        int x = (int)r.x;
        int y = (int)r.y;
        int width = (int)r.width;
        int height = (int)r.height;

        g.setColor(0x10131C);
        g.fillRoundRect(x, y, width, height, CornerRadius, CornerRadius);
        g.setColor(0x3A4252);
        g.drawRoundRect(x, y, width, height, CornerRadius, CornerRadius);

        int contentX = x + 8;
        int contentY = y + 8 + HeaderHeight;
        int contentW = width - 16;
        int contentH = height - 16 - HeaderHeight;

        g.setClip(contentX, contentY, contentW, contentH);
        current.Draw(g, contentX, contentY, contentW, contentH);
        g.setClip(0, 0, GameCanvas.w, GameCanvas.h);
    }

    private void ToLocalPoint(int x, int y, out int localX, out int localY)
    {
        Rect r = GetScreenRect();
        localX = x - (int)r.x - 8;
        localY = y - (int)r.y - 8 - HeaderHeight;
    }
}
