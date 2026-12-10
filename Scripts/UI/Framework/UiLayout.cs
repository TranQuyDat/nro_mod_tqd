using System.Collections.Generic;
using UnityEngine;

public class UiLayout : UI
{
    public List<UI> contents { get; } = new List<UI>();
    public bool HasFocusedTextInput
    {
        get
        {
            for (int i = 0; i < contents.Count; i++)
            {
                UI item = contents[i];
                if (item == null)
                    continue;
                if (item.IsFocused &&
                    (item is UiTextBox || item is UiAreaBox))
                {
                    return true;
                }
                if (item is UiLayout layout && layout.HasFocusedTextInput)
                    return true;
            }
            return false;
        }
    }

    public bool showVerticalScroll { get; set; } = true;
    public bool showHorizontalScroll { get; set; } = true;
    public Color BackgroundColor { get; set; } = new Color32(16, 19, 28, 255);
    public float ScrollX { get; set; }
    public float ScrollY { get; set; }
    public float ScrollSpeed { get; set; } = 24f;

    private bool draggingScroll;
    private int lastMouseX;
    private int lastMouseY;

    public void Init(Color color, Vector2 size, Vector2 pos)
    {
        BackgroundColor = color;
        Width = Mathf.Max(1, Mathf.RoundToInt(size.x));
        Height = Mathf.Max(1, Mathf.RoundToInt(size.y));
        X = Mathf.RoundToInt(pos.x);
        Y = Mathf.RoundToInt(pos.y);
    }

    public void Add(UI ui)
    {
        if (ui != null)
            contents.Add(ui);
    }

    public override void SetActive(bool active)
    {
        base.SetActive(active);
        if (!active)
        {
            draggingScroll = false;
            ClearContentsFocus();
        }
    }

    public int GetContentWidth()
    {
        int maxRight = 0;
        for (int i = 0; i < contents.Count; i++)
        {
            UI item = contents[i];
            if (item != null && item.Active)
                maxRight = Math.max(maxRight, item.X + item.Width + 8);
        }
        return maxRight;
    }

    public int GetContentHeight()
    {
        int maxBottom = 0;
        for (int i = 0; i < contents.Count; i++)
        {
            UI item = contents[i];
            if (item == null || !item.Active)
                continue;

            int bottom = item.Y + item.Height + 8;
            if (item is UiComboBox comboBox && comboBox.Expanded)
                bottom += comboBox.Items.Count * comboBox.Height;
            maxBottom = Math.max(maxBottom, bottom);
        }
        return maxBottom;
    }

    public void ClampScroll()
    {
        int viewWidth = Math.max(1, Width);
        int viewHeight = Math.max(1, Height);
        float maxX = showHorizontalScroll
            ? Mathf.Max(0f, GetContentWidth() - viewWidth)
            : 0f;
        float maxY = showVerticalScroll
            ? Mathf.Max(0f, GetContentHeight() - viewHeight)
            : 0f;

        ScrollX = showHorizontalScroll ? Mathf.Clamp(ScrollX, 0f, maxX) : 0f;
        ScrollY = showVerticalScroll ? Mathf.Clamp(ScrollY, 0f, maxY) : 0f;
    }

    public override void Update()
    {
        if (!Active)
            return;

        for (int i = 0; i < contents.Count; i++)
            contents[i]?.Update();
    }

    public override void UpdateHover(int localX, int localY)
    {
        base.UpdateHover(localX, localY);
        if (!Active)
            return;

        ClampScroll();
        int contentX = localX - X + (int)ScrollX;
        int contentY = localY - Y + (int)ScrollY;
        for (int i = 0; i < contents.Count; i++)
            contents[i]?.UpdateHover(contentX, contentY);
    }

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
