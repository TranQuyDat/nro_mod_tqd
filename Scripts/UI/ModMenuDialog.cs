using System;
using UnityEngine;

public partial class ModMenuDialog : Dialog
{
    internal const int GreenBoxX = 0;
    internal const int GreenBoxY = 0;
    internal const int GreenBoxWidth = 60;
    internal const int GreenBoxHeight = 50;
    private const float ToggleDebounceSeconds = 0.25f;

    private readonly CoordinateHud hud = new CoordinateHud();
    private readonly ModMenuBar bar = new ModMenuBar();
    private readonly ModMenuLayoutHost layoutHost = new ModMenuLayoutHost();

    private bool greenBoxPointerDown;
    private bool initialized;

    private static ModMenuDialog instance;
    private static float lastToggleTime = -1f;
    private static bool menuOpenRequested;

    public static bool IsOpen => instance != null && menuOpenRequested;

    public void Initialize()
    {
        if (initialized)
            return;

        instance = this;
        menuOpenRequested = false;
        GameEvents.OnUpdate += HandleUpdate;
        initialized = true;
    }

    public void Dispose()
    {
        if (!initialized)
            return;

        GameEvents.OnUpdate -= HandleUpdate;
        initialized = false;
        menuOpenRequested = false;
        if (instance == this)
            instance = null;
    }

    public static void ToggleMenu()
    {
        if (instance == null)
            return;

        float now = Time.unscaledTime;
        if (now - lastToggleTime <= ToggleDebounceSeconds)
            return;

        lastToggleTime = now;
        menuOpenRequested = !menuOpenRequested;
        if (!menuOpenRequested)
        {
            instance.layoutHost.Clear();
            instance.bar.ResetPointer();
        }
    }

    internal void CloseMenu()
    {
        if (!menuOpenRequested)
            return;

        menuOpenRequested = false;
        layoutHost.Clear();
        bar.ResetPointer();
    }

    internal static void DrawOverlay(mGraphics graphics)
    {
        if (instance == null || !menuOpenRequested || graphics == null)
            return;

        graphics.setClip(0, 0, GameCanvas.w, GameCanvas.h);
        instance.paint(graphics);
    }

    public void AddOption(ModMenuOption option) => bar.AddOption(option);
    public void ShowLayout(ModMenuLayout newLayout) => layoutHost.SetLayout(newLayout);
    public void HideLayout() => layoutHost.Clear();
    public void DrawHud() => hud.Draw();

    public void HandleGuiEvent(Event guiEvent)
    {
        if (guiEvent == null || !IsOpen)
            return;

        float zoom = mGraphics.zoomLevel;
        if (zoom <= 0f)
            return;

        Vector2 guiMouse = guiEvent.mousePosition;
        if (!IsPointerOverMenu(guiMouse, zoom))
            return;

        if (guiEvent.type != EventType.MouseDown &&
            guiEvent.type != EventType.MouseUp &&
            guiEvent.type != EventType.MouseDrag &&
            guiEvent.type != EventType.ScrollWheel)
        {
            return;
        }

        if (guiEvent.type == EventType.ScrollWheel)
            layoutHost.Scroll(guiMouse, zoom, guiEvent.delta.y);

        GameCanvas.clearAllPointerEvent();
        guiEvent.Use();
    }

    public override void paint(mGraphics g)
    {
        bar.Paint(g);
        layoutHost.Paint(g);
    }
}
