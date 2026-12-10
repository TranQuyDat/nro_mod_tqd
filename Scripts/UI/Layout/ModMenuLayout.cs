using UnityEngine;

public abstract class ModMenuLayout
{
    protected readonly UiLayout root = new UiLayout();
    public bool HasFocusedTextInput => root.HasFocusedTextInput;

    protected ModMenuLayout()
    {
        root.BackgroundColor = Color.clear;
        root.showHorizontalScroll = false;
        root.showVerticalScroll = false;
    }

    public virtual void Draw(mGraphics g, int x, int y, int width, int height)
    {
        root.Init(Color.clear, new Vector2(width, height), Vector2.zero);
        root.Draw(g, x, y);
    }

    public virtual void Update()
    {
        root.Update();
    }

    public virtual void PointerDown(int x, int y)
    {
        root.PointerDown(x, y);
    }

    public virtual void PointerMove(int x, int y)
    {
        root.PointerMove(x, y);
    }

    public virtual void PointerHover(int x, int y)
    {
        root.UpdateHover(x, y);
    }

    public virtual void PointerUp(int x, int y)
    {
        root.PointerUp(x, y);
    }

    public virtual void PointerScroll(int x, int y, float amount)
    {
        root.Scroll(x, y, amount);
    }

    public virtual bool KeyInput(KeyCode key, char ch)
    {
        return root.KeyInput(key, ch);
    }
}

