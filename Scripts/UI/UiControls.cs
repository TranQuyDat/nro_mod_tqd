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

public sealed class UiAreaBox : UI
{
    public string Text { get; set; } = string.Empty;
    public string Placeholder { get; set; } = string.Empty;
    public Action<string> OnChanged { get; set; }

    public UiAreaBox(string placeholder = "", Action<string> onChanged = null)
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

        if (key == KeyCode.Return || key == KeyCode.KeypadEnter)
        {
            Text += "\n";
            OnChanged?.Invoke(Text);
            return true;
        }

        if (ch >= ' ' && ch != (char)127)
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

        ModUiDraw.DrawAreaBox(
            g, Text, Placeholder, ox + X, oy + Y,
            Width, Height, IsHovered, IsFocused);
    }
}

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
