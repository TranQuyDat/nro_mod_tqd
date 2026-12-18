using System.Collections.Generic;
using UnityEngine;

public partial class UiLayout : UI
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
}
