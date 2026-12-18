using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class UiTextBox : UI
{
    public string Text { get; set; } = string.Empty;
    public string Placeholder { get; set; } = string.Empty;
    public int MaxLength { get; set; } = 64;
    public Action<string> OnChanged { get; set; }

    public UiTextBox(string placeholder = "", Action<string> onChanged = null)
    {
        Placeholder = placeholder;
        OnChanged = onChanged;
    }

    public override bool KeyInput(KeyCode key, char ch)
    {
        if (!Active || !IsFocused || !Enabled)
            return false;

        if (key == KeyCode.Backspace)
        {
            if (Text.Length > 0)
            {
                Text = Text.Substring(0, Text.Length - 1);
                OnChanged?.Invoke(Text);
            }
            return true;
        }

        if (ch >= ' ' && ch != (char)127 && Text.Length < MaxLength)
        {
            Text += ch;
            OnChanged?.Invoke(Text);
            return true;
        }

        return false;
    }

    public override void Draw(mGraphics g, int ox, int oy)
    {
        if (!Active)
            return;

        ModUiDraw.DrawTextBox(
            g, Text, Placeholder, ox + X, oy + Y,
            Width, Height, IsHovered, IsFocused);
    }
}
