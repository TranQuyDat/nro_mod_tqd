using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using UnityEngine;

internal sealed class WindowManager
{
    private const int SwMinimize = 6;
    private const int SwRestore = 9;
    private const int MinimizedFrameRate = 5;
    private const int RestoredFrameRate = 60;

    private static readonly IntPtr InvalidWindowHandle = IntPtr.Zero;

    private IntPtr windowHandle;
    private bool initialized;
    private bool isMinimized;
    private bool warnedAboutMissingWindow;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool ShowWindow(IntPtr window, int command);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetForegroundWindow(IntPtr window);

    public void Initialize()
    {
        if (initialized)
            return;

        GameEvents.OnUpdate += OnUpdate;
        initialized = true;
    }

    public void Dispose()
    {
        if (!initialized)
            return;

        GameEvents.OnUpdate -= OnUpdate;
        initialized = false;
    }

    private void OnUpdate()
    {
        if (Input.GetKeyDown(KeyCode.F10))
            ToggleWindowState();
    }

    private void ToggleWindowState()
    {
        if (Environment.OSVersion.Platform != PlatformID.Win32NT)
        {
            if (!warnedAboutMissingWindow)
            {
                UnityEngine.Debug.LogWarning(
                    "[WindowManager] F10 window control is only available on Windows/Wine.");
                warnedAboutMissingWindow = true;
            }

            return;
        }

        if (windowHandle == InvalidWindowHandle)
        {
            using (Process process = Process.GetCurrentProcess())
                windowHandle = process.MainWindowHandle;
        }

        if (windowHandle == InvalidWindowHandle)
        {
            if (!warnedAboutMissingWindow)
            {
                UnityEngine.Debug.LogWarning(
                    "[WindowManager] Could not find the game window handle.");
                warnedAboutMissingWindow = true;
            }

            return;
        }

        isMinimized = !isMinimized;
        if (isMinimized)
        {
            ShowWindow(windowHandle, SwMinimize);
            Application.targetFrameRate = MinimizedFrameRate;
            return;
        }

        ShowWindow(windowHandle, SwRestore);
        SetForegroundWindow(windowHandle);
        Application.targetFrameRate = RestoredFrameRate;
    }
}
