using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class UiComboBox : UI
{
    public List<string> Items { get; } = new List<string>();
    public int SelectedIndex { get; set; }
    public Action<int, string> OnSelect { get; set; }
    public bool Expanded { get; set; }

    public UiComboBox(
        IEnumerable<string> items = null,
        Action<int, string> onSelect = null)
    {
        if (items != null)
            Items.AddRange(items);

        OnSelect = onSelect;
    }

    public string SelectedItem =>
        SelectedIndex >= 0 && SelectedIndex < Items.Count
            ? Items[SelectedIndex]
            : string.Empty;

    public override void SetActive(bool active)
    {
        base.SetActive(active);
        if (!active)
            Expanded = false;
    }

    public override void SetFocus(bool focused)
    {
        base.SetFocus(focused);
        if (!focused)
            Expanded = false;
    }

    public override bool PointerDown(int lx, int ly)
    {
        if (!Active || !Enabled)
            return false;

        if (Expanded)
        {
            for (int i = 0; i < Items.Count; i++)
            {
                int iy = Y + Height + i * Height;
                if (lx >= X && lx <= X + Width &&
                    ly >= iy && ly <= iy + Height)
                {
                    SelectedIndex = i;
                    Expanded = false;
                    SoundMn.gI().buttonClick();
                    OnSelect?.Invoke(SelectedIndex, SelectedItem);
                    return true;
                }
            }
        }

        if (Contains(lx, ly))
        {
            SetFocus(true);
            Expanded = !Expanded;
            SoundMn.gI().buttonClick();
            return true;
        }

        Expanded = false;
        SetFocus(false);
        return false;
    }

    public override void Draw(mGraphics g, int ox, int oy)
    {
        if (!Active)
            return;

        ModUiDraw.DrawComboBox(
            g, SelectedItem, Items, SelectedIndex, Expanded,
            ox + X, oy + Y, Width, Height, IsHovered);
    }
}
