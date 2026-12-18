using UnityEngine;

public partial class UiLayout
{
    public override bool PointerDown(int localX, int localY)
    {
        if (!Active || !Enabled)
            return false;
        if (!Contains(localX, localY))
        {
            SetFocus(false);
            ClearContentsFocus();
            return false;
        }

        SetFocus(true);
        ClampScroll();
        int contentX = localX - X + (int)ScrollX;
        int contentY = localY - Y + (int)ScrollY;

        for (int i = contents.Count - 1; i >= 0; i--)
        {
            UI item = contents[i];
            if (item != null && item.PointerDown(contentX, contentY))
            {
                ClearContentsFocusExcept(item);
                draggingScroll = false;
                return true;
            }
        }

        ClearContentsFocus();
        draggingScroll = showHorizontalScroll || showVerticalScroll;
        lastMouseX = localX;
        lastMouseY = localY;
        return true;
    }

    public override void PointerMove(int localX, int localY)
    {
        if (!Active)
            return;

        if (draggingScroll)
        {
            if (showHorizontalScroll)
                ScrollX += lastMouseX - localX;
            if (showVerticalScroll)
                ScrollY += lastMouseY - localY;
            lastMouseX = localX;
            lastMouseY = localY;
            ClampScroll();
            return;
        }

        int contentX = localX - X + (int)ScrollX;
        int contentY = localY - Y + (int)ScrollY;
        for (int i = 0; i < contents.Count; i++)
            contents[i]?.PointerMove(contentX, contentY);
    }

    public override void PointerUp(int localX, int localY)
    {
        draggingScroll = false;
        if (!Active)
            return;

        int contentX = localX - X + (int)ScrollX;
        int contentY = localY - Y + (int)ScrollY;
        for (int i = contents.Count - 1; i >= 0; i--)
            contents[i]?.PointerUp(contentX, contentY);
    }

    public override bool Scroll(int localX, int localY, float deltaY)
    {
        if (!Active || !Contains(localX, localY))
            return false;

        ClampScroll();
        int contentX = localX - X + (int)ScrollX;
        int contentY = localY - Y + (int)ScrollY;
        for (int i = contents.Count - 1; i >= 0; i--)
        {
            if (contents[i] != null &&
                contents[i].Scroll(contentX, contentY, deltaY))
            {
                return true;
            }
        }

        bool shift = Input.GetKey(KeyCode.LeftShift) ||
                     Input.GetKey(KeyCode.RightShift);
        if (shift && showHorizontalScroll)
            ScrollX += deltaY * ScrollSpeed;
        else if (showVerticalScroll)
            ScrollY += deltaY * ScrollSpeed;
        else if (showHorizontalScroll)
            ScrollX += deltaY * ScrollSpeed;
        else
            return false;

        ClampScroll();
        return true;
    }

    public override bool KeyInput(KeyCode key, char ch)
    {
        if (!Active)
            return false;

        for (int i = contents.Count - 1; i >= 0; i--)
        {
            if (contents[i] != null && contents[i].KeyInput(key, ch))
                return true;
        }
        return false;
    }

    public override void Draw(mGraphics g, int contentOriginX, int contentOriginY)
    {
        if (!Active)
            return;

        ClampScroll();
        int screenX = contentOriginX + X;
        int screenY = contentOriginY + Y;

        if (BackgroundColor.a > 0)
            ModUiDraw.DrawLayoutBox(g, screenX, screenY, Width, Height, BackgroundColor);

        g.setClip(screenX, screenY, Width, Height);
        int itemOriginX = screenX - (int)ScrollX;
        int itemOriginY = screenY - (int)ScrollY;
        for (int i = 0; i < contents.Count; i++)
            contents[i]?.Draw(g, itemOriginX, itemOriginY);

        int contentWidth = showHorizontalScroll ? GetContentWidth() : Width;
        int contentHeight = showVerticalScroll ? GetContentHeight() : Height;
        ModUiDraw.DrawScrollBars(
            g, screenX, screenY, Width, Height,
            contentWidth, contentHeight,
            showHorizontalScroll ? ScrollX : 0f,
            showVerticalScroll ? ScrollY : 0f);
        g.setClip(0, 0, GameCanvas.w, GameCanvas.h);
    }

    private void ClearContentsFocus()
    {
        for (int i = 0; i < contents.Count; i++)
        {
            UI item = contents[i];
            if (item == null)
                continue;

            item.SetFocus(false);
            if (item is UiLayout layout)
                layout.ClearContentsFocus();
        }
    }

    private void ClearContentsFocusExcept(UI except)
    {
        for (int i = 0; i < contents.Count; i++)
        {
            UI item = contents[i];
            if (item == null || item == except)
                continue;

            item.SetFocus(false);
            if (item is UiLayout layout)
                layout.ClearContentsFocus();
        }
    }
}
