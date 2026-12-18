using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class UiBtn : UI
{
    public string Text { get; set; }
    public Action OnClick { get; set; }
    public int NormalColor { get; set; } = 0x343942;
    private bool pressed;

    public UiBtn(string text = "", Action onClick = null)
    {
        Text = text;
        OnClick = onClick;
    }

    public override void SetActive(bool active)
    {
        base.SetActive(active);
        if (!active)
            pressed = false;
    }

    public override bool PointerDown(int lx, int ly)
    {
        if (!base.PointerDown(lx, ly))
            return false;

        pressed = true;
        return true;
    }

    public override void PointerUp(int lx, int ly)
    {
        if (pressed && Active && Enabled && Contains(lx, ly))
        {
            SoundMn.gI().buttonClick();
            OnClick?.Invoke();
        }

        pressed = false;
    }

    public override void Draw(mGraphics g, int ox, int oy)
    {
        if (!Active)
            return;

        ModUiDraw.DrawButton(
            g, Text, ox + X, oy + Y, Width, Height,
            IsHovered, pressed, Enabled, NormalColor);
    }
}
