using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class UiLabel : UI
{
    public string Text { get; set; }
    public int Align { get; set; }

    public UiLabel(string text = "") => Text = text;

    public override void Draw(mGraphics g, int ox, int oy)
    {
        if (!Active)
            return;

        ModUiDraw.DrawLabel(g, Text, ox + X, oy + Y, Width, Height, Align);
    }
}
