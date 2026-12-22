using System;
using System.Collections.Generic;
using UnityEngine;

public partial class AutoMap
{
    public enum AutoMapState { Stopped, Ready, Acting, WaitingForMap }

    public static AutoMap Instance { get; private set; }

    private readonly List<MapEdge> route = new List<MapEdge>();
    private readonly CalichHandler calichHandler = new CalichHandler();
    private readonly CapsuleTravelHandler capsuleTravelHandler = new CapsuleTravelHandler();
    private CharMod charMod;
    public AutoMapState CurrentState { get; private set; }
    private int targetMapId;
    private int activeMapId;
    private int npcOptionIndex;
    private float nextActionTime;
    private bool initialized;

    // --- BIẾN CHỐNG LẶP VÔ HẠN (CHỈ DỪNG KHI QUÁ MaxStepRetries) ---
    private const int MaxStepRetries = 3;
    private const float RetryCooldown = 2.0f; // Chờ tối thiểu 2 giây giữa mỗi lần thử chuyển map
    private int currentStepAttempts;
    private int lastAttemptedNextMapId = -1;
    private float nextRetryCheckTime;

    public bool IsRunning => CurrentState != AutoMapState.Stopped;

    internal void Initialize(CharMod characterMod)
    {
        if (initialized)
            return;
        Instance = this;
        charMod = characterMod;
        GameEvents.OnSendChat += HandleChat;
        initialized = true;
    }

    public void Shutdown()
    {
        Stop();
        if (!initialized)
            return;

        GameEvents.OnSendChat -= HandleChat;
        initialized = false;
    }

    public void LoadData()
    {
        MapRouteRepository.LoadData();
    }

    public bool Start(int mapId)
    {
        Reset();
        targetMapId = mapId;
        activeMapId = TileMap.mapID;

        if (activeMapId == targetMapId)
        {
            ShowInfo("Đã ở map đích!");
            return true;
        }

        if (!FindRoute(activeMapId, targetMapId, route))
        {
            ShowInfo("Không tìm thấy đường đi!");
            return false;
        }

        ResetStepWatchdog();
        ShowInfo("Đã tìm thấy " + route.Count + " bước");
        CurrentState = AutoMapState.Ready;
        return true;
    }

    private void ResetStepWatchdog()
    {
        currentStepAttempts = 0;
        lastAttemptedNextMapId = -1;
        nextRetryCheckTime = 0f;
    }

    public void Stop()
    {
        Reset();
    }

    public void Reset()
    {
        bool wasRunning = IsRunning;
        if (wasRunning)
        {
            Char.isLockKey = false;
            GameScr gameScreen = GameScr.gI();
            if (gameScreen != null)
                gameScreen.isLockKey = false;
            if (charMod != null)
                charMod.StopMovement();

            if (GameCanvas.menu != null)
                GameCanvas.menu.showMenu = false;
            ChatPopup.currChatPopup = null;
            ChatPopup.serverChatPopUp = null;
            InfoDlg.hide();
            if (GameCanvas.currentDialog != null)
                GameCanvas.endDlg();
            GameCanvas.clearAllPointerEvent();

            Char character = Char.myCharz();
            if (character != null)
            {
                character.isTeleport = false;
                character.isHide = false;
                character.statusMe = Char.A_STAND;

                GameScr.cmtoX = character.cx - GameScr.gW2;
                GameScr.cmtoY = character.cy - GameScr.gH23;
                GameScr.cmx = GameScr.cmtoX;
                GameScr.cmy = GameScr.cmtoY;
                GameScr.cmvx = 0;
                GameScr.cmvy = 0;
            }
        }

        route.Clear();
        CurrentState = AutoMapState.Stopped;
        calichHandler.Reset();
        capsuleTravelHandler.Reset();
        npcOptionIndex = 0;
        nextActionTime = 0f;
        ResetStepWatchdog();
    }

    private bool HandleChat(string text)
    {
        if (string.IsNullOrEmpty(text))
            return false;

        string command = text.Trim();
        if (!command.StartsWith("automap", StringComparison.OrdinalIgnoreCase))
            return false;

        int mapId;
        if (int.TryParse(command.Substring(7).Trim(), out mapId))
            Start(mapId);
        else
            ShowInfo("Sai cú pháp: automap[idmap]");

        ChatTextField.gI().isShow = false;
        return true;
    }

    public void Update()
    {
        switch (CurrentState)
        {
            case AutoMapState.Stopped:
                return;
            case AutoMapState.Ready:
            case AutoMapState.Acting:
            case AutoMapState.WaitingForMap:
                break;
            default:
                Reset();
                return;
        }

        int mapId = TileMap.mapID;
        if (mapId != activeMapId)
        {
            if (!CheckMapLoadDataAll())
                return;

            ResetStepWatchdog();

            if (capsuleTravelHandler.IsWaitingForMap)
            {
                activeMapId = mapId;
                capsuleTravelHandler.Complete();
                route.Clear();
                CurrentState = AutoMapState.Ready;
                nextActionTime = 0f;
                npcOptionIndex = 0;
                if (mapId != targetMapId && !FindRoute(mapId, targetMapId, route))
                    StopWithError("Không tìm thấy đường từ map " + mapId + ".");
                return;
            }

            int expectedNextMapId = activeMapId;
            if (route.Count > 0 && (route[0].type == 0 || route[0].type == 1))
            {
                expectedNextMapId = route[0].nextMapId;
                route.RemoveAt(0);
            }

            activeMapId = mapId;
            CurrentState = AutoMapState.Ready;
            nextActionTime = 0f;
            npcOptionIndex = 0;
            if (calichHandler.IsActive)
            {
                if (mapId != expectedNextMapId)
                    route.Clear();
            }
            else
            {
                wrongRoute(expectedNextMapId);
            }
            return;
        }

        Char character = Char.myCharz();
        if (character != null && character.isTeleport)
            return;

        if (mapId == targetMapId && !calichHandler.IsActive && route.Count == 0)
        {
            Stop();
            ShowInfo("Đã đến map đích!");
            return;
        }

        if (!CheckMapLoadDataAll() || Time.realtimeSinceStartup < nextActionTime)
            return;

        if (capsuleTravelHandler.IsPending &&
            capsuleTravelHandler.Process(targetMapId, FindRoute))
        {
            return;
        }

        if (CurrentState == AutoMapState.Ready && ModEntry.IsGameBusy())
            return;

        if (calichHandler.Process(
            route,
            mapId,
            FindRoute,
            () => StopWithError("Không tìm thấy NPC Calich!")))
        {
            if (IsRunning && calichHandler.IsActive && route.Count > 0)
                stepMap(mapId);
            return;
        }

        if (CurrentState == AutoMapState.Ready &&
            capsuleTravelHandler.Process(targetMapId, FindRoute))
        {
            return;
        }

        // Chỉ kiểm tra duy nhất số lần thử vượt quá MaxStepRetries (có chờ RetryCooldown mỗi lượt)
        if (route.Count > 0)
        {
            int nextMap = route[0].nextMapId;
            if (lastAttemptedNextMapId != nextMap)
            {
                lastAttemptedNextMapId = nextMap;
                currentStepAttempts = 0;
                nextRetryCheckTime = Time.realtimeSinceStartup + RetryCooldown;
            }

            if (CurrentState == AutoMapState.WaitingForMap)
            {
                if (Time.realtimeSinceStartup < nextRetryCheckTime)
                    return;

                currentStepAttempts++;
                nextRetryCheckTime = Time.realtimeSinceStartup + RetryCooldown;

                if (currentStepAttempts >= MaxStepRetries)
                {
                    StopWithError("Không thể sang map " + nextMap + " sau " + MaxStepRetries + " lần thử!");
                    return;
                }
            }
        }

        stepMap(mapId);
    }
}
