using System;
using UnityEngine;

public class ModMenuDialog : Dialog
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

    private void HandleUpdate()
    {
        hud.Update();

        float zoom = mGraphics.zoomLevel;
        if (zoom <= 0f)
            return;

        Vector3 mouse = Input.mousePosition;
        int x = (int)(mouse.x / zoom);
        int y = (int)((Screen.height - mouse.y) / zoom) + mGraphics.addYWhenOpenKeyBoard;

        if (HandleGreenBoxToggle(x, y))
            return;

        if (Input.GetKeyDown(KeyCode.X) && !IsTextInputActive())
            ToggleMenu();

        if (!menuOpenRequested)
            return;

        HandleKeyboardInput();
        bar.UpdateSpring();
        bar.UpdateHover(x, y);
        layoutHost.UpdateHover(x, y);

        if (Input.GetMouseButtonDown(0))
        {
            if (!layoutHost.PointerDown(x, y))
                bar.PointerDown(x, y);
        }

        if (Input.GetMouseButton(0))
        {
            if (!layoutHost.PointerMove(x, y))
                bar.PointerMove(x);
        }

        if (Input.GetMouseButtonUp(0))
        {
            if (!layoutHost.PointerUp(x, y))
                bar.PointerUp(x, y, this);
        }

        bool inside = IsPointerOverMenu(new Vector2(mouse.x, Screen.height - mouse.y), zoom) ||
                      bar.IsDragging || layoutHost.IsInteracting;

        if (inside && (Input.GetMouseButtonDown(0) || Input.GetMouseButton(0) || Input.GetMouseButtonUp(0)))
            GameCanvas.clearAllPointerEvent();
    }

    private void HandleKeyboardInput()
    {
        if (Input.GetKeyDown(KeyCode.Backspace))
            layoutHost.KeyInput(KeyCode.Backspace, '\0');
        if (Input.GetKeyDown(KeyCode.Return))
            layoutHost.KeyInput(KeyCode.Return, '\0');
        if (Input.GetKeyDown(KeyCode.KeypadEnter))
            layoutHost.KeyInput(KeyCode.KeypadEnter, '\0');

        string input = Input.inputString;
        for (int i = 0; i < input.Length; i++)
        {
            char character = input[i];
            if (character >= ' ' && character != (char)127)
                layoutHost.KeyInput(KeyCode.None, character);
        }
    }

    private bool HandleGreenBoxToggle(int x, int y)
    {
        bool inside = x >= GreenBoxX && x <= GreenBoxX + GreenBoxWidth &&
                      y >= GreenBoxY && y <= GreenBoxY + GreenBoxHeight;

        if (Input.GetMouseButtonDown(0) && inside)
        {
            greenBoxPointerDown = true;
            GameCanvas.clearAllPointerEvent();
        }

        if (!greenBoxPointerDown)
            return false;

        GameCanvas.clearAllPointerEvent();
        if (Input.GetMouseButtonUp(0))
        {
            greenBoxPointerDown = false;
            if (inside)
            {
                SoundMn.gI().buttonClick();
                ToggleMenu();
            }
            return true;
        }

        if (Input.GetMouseButton(0))
            return true;

        greenBoxPointerDown = false;
        return false;
    }

    private static bool IsPointerOverMenu(Vector2 guiMouse, float zoom)
    {
        if (instance == null)
            return false;

        if (instance.layoutHost.HasLayout)
        {
            Rect r = instance.layoutHost.GetScreenRect();
            Rect scaled = new Rect(r.x * zoom, r.y * zoom, r.width * zoom, r.height * zoom);
            if (scaled.Contains(guiMouse))
                return true;
        }

        return instance.bar.ContainsGuiPoint(guiMouse, zoom) ||
               instance.bar.IsDragging ||
               instance.layoutHost.IsInteracting;
    }

    internal static bool ShouldBlockGameInput()
    {
        if (!IsOpen || instance == null)
            return false;

        float zoom = mGraphics.zoomLevel;
        if (zoom <= 0f)
            return false;

        Vector3 mouse = Input.mousePosition;
        Vector2 guiMouse = new Vector2(mouse.x, Screen.height - mouse.y);
        Rect layoutRect = instance.layoutHost.HasLayout
            ? instance.layoutHost.GetScreenRect()
            : new Rect();
        bool insideLayout = instance.layoutHost.HasLayout &&
            GameCanvas.isPointerHoldIn(
                (int)layoutRect.x,
                (int)layoutRect.y,
                (int)layoutRect.width,
                (int)layoutRect.height);

        bool pointerActive =
            GameCanvas.isPointerDown ||
            GameCanvas.isPointerClick ||
            GameCanvas.isPointerJustRelease ||
            Input.GetMouseButtonDown(0) ||
            Input.GetMouseButton(0) ||
            Input.GetMouseButtonUp(0);

        return pointerActive &&
               (insideLayout ||
                IsPointerOverMenu(guiMouse, zoom) ||
                instance.bar.IsDragging ||
                instance.layoutHost.IsInteracting);
    }

    private static bool IsTextInputActive()
    {
        if (instance != null && instance.layoutHost.HasFocusedTextInput)
            return true;

        ChatTextField chat = ChatTextField.gI();
        if (chat != null && chat.isShow)
            return true;

        TField activeField = TField.currentTField;
        if (activeField == null || !activeField.isFocus)
            return false;

        return chat == null || !object.ReferenceEquals(activeField, chat.tfChat);
    }
}
