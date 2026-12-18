using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class UiCheckbox : UI
{
    public string Label { get; set; }
    public bool Checked { get; set; }
    public Action<bool> OnChanged { get; set; }

    public UiCheckbox(
        string label = "", bool isChecked = false,
        Action<bool> onChanged = null)
    {
        Label = label;
        Checked = isChecked;
        OnChanged = onChanged;
    }

    public override bool PointerDown(int lx, int ly)
    {
        if (!base.PointerDown(lx, ly))
            return false;

        Checked = !Checked;
        SoundMn.gI().buttonClick();
        OnChanged?.Invoke(Checked);
        return true;
    }

    public override void Draw(mGraphics g, int ox, int oy)
    {
        if (!Active)
            return;

        ModUiDraw.DrawCheckBox(
            g, Label, Checked, ox + X, oy + Y, Width, Height, IsHovered);
    }
}
