using System;
using System.Collections.Generic;
using BepInEx;
using HarmonyLib;
using UnityEngine;

[BepInPlugin("com.dragonboy.test", "DragonBoy Test", "1.0.0")]
class ModLoader : BaseUnityPlugin
{
    public static ModLoader Instance { get; private set; }
    private ModMenuDialog menu;
    private ActionManager actionManager;
    private Harmony harmony;
    private string coordinateHudText = string.Empty;
    private GUIStyle coordinateHudStyle;
    public CharMod charMod {get; private set;}
    public AutoMap autoMap {get; private set;}


    private void Awake()
    {
        Instance = this;
        charMod = new();
        autoMap = new();
        harmony = new Harmony("com.dragonboy.mod");
        actionManager = new ActionManager();
        Application.targetFrameRate = 60;

        PatchTeleport();
    }
    
    private void Start()
    {
        autoMap.LoadData();
        harmony.PatchAll();
        actionManager.Init();
        SetGameSpeed(2f);
        menu = new ModMenuDialog();
        menu.AddOption(new ToggleMenuOption("Auto Play", CmType.AUTO_TRAIN));
        menu.AddOption(new ToggleMenuOption("Auto Pickup", CmType.AUTO_PICKUP));
        menu.AddOption(new ToggleMenuOption("Auto Revive", CmType.AUTO_REVIVE));
        menu.AddOption(new LayoutMenuOption("Map",LayoutType.MAP_LAYOUT));
        menu.AddOption(new LayoutMenuOption("Settings",LayoutType.SETTINGS_LAYOUT));
    }

    private void LateUpdate()
    {   
        if(Time.timeScale != 2)
            SetGameSpeed(2f);
    }

    private void Update()
    {
        MapRouteStore.Store();

        Char character = Char.myCharz();
        if (character != null)
            coordinateHudText = "X: " + character.cx + " Y: " + character.cy;
        else
            coordinateHudText = string.Empty;

        if (menu == null)
            return;

        if (Input.GetKeyDown(KeyCode.X))
        {
            if (GameCanvas.currentDialog == menu)
                GameCanvas.endDlg();
            else
                GameCanvas.currentDialog = menu;
        }

        if (GameCanvas.currentDialog != menu)
            return;

        Vector3 mouse = Input.mousePosition;
        int x = (int)(mouse.x / mGraphics.zoomLevel);
        int y = (int)((Screen.height - mouse.y) / mGraphics.zoomLevel)
            + mGraphics.addYWhenOpenKeyBoard;

        if (Input.GetMouseButtonDown(0))
            menu.PointerDown(x, y);

        if (Input.GetMouseButton(0))
            menu.PointerMove(x, y);

        if (Input.GetMouseButtonUp(0))
            menu.PointerUp(x, y);
    }
    public static bool IsGameBusy()
    {
        return Char.isLockKey
            || GameCanvas.isLoading
            || InfoDlg.isShow
            || GameCanvas.isWait()
            || Char.myCharz().statusMe == 14;
    }

    private void OnGUI()
    {
        if (!string.IsNullOrEmpty(coordinateHudText))
        {
            if (coordinateHudStyle == null)
            {
                coordinateHudStyle = new GUIStyle(GUI.skin.label);
                coordinateHudStyle.normal.textColor = new Color32(0, 0, 139, 255);
            }

            GUI.Label(
                new Rect(10f, 10f, 220f, 24f),
                coordinateHudText,
                coordinateHudStyle);
        }
    }

    private void OnDestroy()
    {
        if (menu != null && GameCanvas.currentDialog == menu)
            GameCanvas.endDlg();
 
        if (harmony != null)
            harmony.UnpatchSelf();
    }

    public static void SetGameSpeed(float speed)
    {
        Time.timeScale = speed;
        // Giữ nguyên nhịp xử lý Input/Logic ở mức 0.02s gốc của Unity, tránh kẹt chuột và phím Enter!
        Time.fixedDeltaTime = 0.02f * speed; 
    }


    private void PatchTeleport()
    {
        harmony.Patch(
            original: AccessTools.Method(
                typeof(Teleport), nameof(Teleport.addTeleport)),
            prefix: new HarmonyMethod(
                typeof(ModLoader), nameof(SkipTeleportPrefix)));
    }

    private static bool SkipTeleportPrefix(Teleport p)
    {
        Char character = Char.myCharz();
        if (p != null && character != null &&
            p.id == character.charID)
        {
            character.isTeleport = false;
            character.statusMe = Char.A_STAND;
            character.cy = p.y2;
            Service.gI().charMove();
            return false;
        }

        return true;
    }
}
