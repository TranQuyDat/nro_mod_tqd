using System;
using BepInEx;
using HarmonyLib;
using UnityEngine;

[BepInPlugin("com.dragonboy.test", "DragonBoy Test", "1.0.0")]
class ModEntry : BaseUnityPlugin
{
    public static ModEntry Instance { get; private set; }

    private ModMenuDialog menu;
    private ActionManager actionManager;
    private Harmony harmony;
    private TeleportHandler teleportHandler;
    private WindowManager windowManager;

    public CharMod charMod { get; private set; }
    public AutoMap autoMap { get; private set; }

    private void Awake()
    {
        Instance = this;

        charMod = new CharMod();
        autoMap = new AutoMap();
        teleportHandler = new TeleportHandler();
        windowManager = new WindowManager();
        actionManager = new ActionManager();

        menu = new ModMenuDialog();
        menu.AddOption(new ToggleMenuOption("Auto Play", CmType.AUTO_TRAIN));
        menu.AddOption(new ToggleMenuOption("Auto Pickup", CmType.AUTO_PICKUP));
        menu.AddOption(new ToggleMenuOption("Auto Revive", CmType.AUTO_REVIVE));
        menu.AddOption(new LayoutMenuOption("Map", LayoutType.MAP_LAYOUT));
        menu.AddOption(new LayoutMenuOption("Settings", LayoutType.SETTINGS_LAYOUT));

        MapRouteRecorder.Initialize();
        autoMap.Initialize(charMod);
        teleportHandler.Initialize();
        windowManager.Initialize();
        menu.Initialize();
        actionManager.Init();

        PacketGovernor packetGovernor = PacketGovernor.gI();
        packetGovernor.RawSend = SessionSendPatch.SendOriginal;

        harmony = new Harmony("com.dragonboy.mod");
        harmony.PatchAll();
        SetGameSpeed(2f);
    }

    private void Start()
    {
        autoMap.LoadData();
    }

    private void Update()
    {
        try
        {
            autoMap.Update();
        }
        catch (Exception exception)
        {
            Debug.LogError("[ModEntry] AutoMap update failed: " + exception);
        }

        try
        {
            GameEvents.RaiseUpdate();
        }
        catch (Exception exception)
        {
            Debug.LogError("[ModEntry] Update dispatch failed: " + exception);
        }
        PacketGovernor.gI().Update();

    }

    private void LateUpdate()
    {
        if (Time.timeScale != 2f)
            SetGameSpeed(2f);
    }

    private void OnGUI()
    {
        if (menu != null)
        {
            menu.HandleGuiEvent(Event.current);
            menu.DrawHud();
        }
    }

    public static bool IsGameBusy()
    {
        Char character = Char.myCharz();
        return character == null ||
               Char.isLockKey ||
               GameCanvas.isLoading ||
               InfoDlg.isShow ||
               GameCanvas.isWait() ||
               character.statusMe == 14;
    }

    public static void SetGameSpeed(float speed)
    {
        Time.timeScale = speed;
        Time.fixedDeltaTime = 0.02f * speed;
    }

    private void OnDestroy()
    {
        if (menu != null)
        {
            menu.Dispose();
            if (GameCanvas.currentDialog == menu)
                GameCanvas.endDlg();
        }

        if (windowManager != null)
            windowManager.Dispose();
        if (teleportHandler != null)
            teleportHandler.Dispose();
        if (autoMap != null)
            autoMap.Shutdown();

        MapRouteRecorder.Shutdown();
        if (actionManager != null)
            actionManager.Dispose();
        if (harmony != null)
            harmony.UnpatchSelf();

        PacketGovernor packetGovernor = PacketGovernor.gI();
        packetGovernor.Clear();
        packetGovernor.RawSend = null;

        if (Instance == this)
            Instance = null;
    }
}
