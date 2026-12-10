using UnityEngine;

public abstract class UI
{
    public int X { get; set; }
    public int Y { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public bool Active { get; private set; } = true;
    public bool Enabled { get; set; } = true;
    public bool IsHovered { get; protected set; }
    public bool IsFocused { get; protected set; }

    public virtual void SetActive(bool active)
    {
        Active = active;
        if (!active)
        {
            IsHovered = false;
            IsFocused = false;
        }
    }

    public virtual void SetFocus(bool focused) => IsFocused = focused;

    public virtual void Update() { }

    public abstract void Draw(mGraphics g, int contentOriginX, int contentOriginY);

    public virtual void UpdateHover(int localX, int localY)
    {
        IsHovered = Active && Enabled && Contains(localX, localY);
    }

    public virtual bool PointerDown(int localX, int localY)
    {
        if (!Active || !Enabled)
            return false;

        bool hit = Contains(localX, localY);
        SetFocus(hit);
        return hit;
    }

    public virtual void PointerMove(int localX, int localY) { }
    public virtual void PointerUp(int localX, int localY) { }
    public virtual bool Scroll(int localX, int localY, float deltaY) => false;
    public virtual bool KeyInput(KeyCode key, char ch) => false;

    public bool Contains(int px, int py)
    {
        return px >= X && px <= X + Width && py >= Y && py <= Y + Height;
    }
}
