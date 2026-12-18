using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class UiToggle : UI
{
    public string Label { get; set; }
    public bool Value { get; set; }
    public Action<bool> OnChanged { get; set; }

    public UiToggle(
        string label = "", bool value = false,
        Action<bool> onChanged = null)
    {
        Label = label;
        Value = value;
        OnChanged = onChanged;
    }

    public override bool PointerDown(int lx, int ly)
    {
        if (!base.PointerDown(lx, ly))
            return false;

        Value = !Value;
        SoundMn.gI().buttonClick();
        OnChanged?.Invoke(Value);
        return true;
    }

    public override void Draw(mGraphics g, int ox, int oy)
    {
        if (!Active)
            return;

        ModUiDraw.DrawToggle(
            g, Label, Value, ox + X, oy + Y, Width, Height, IsHovered);
    }
}
