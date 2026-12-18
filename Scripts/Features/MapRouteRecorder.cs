using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

internal static class MapRouteRecorder
{
    private enum RecorderState { Stopped, Recording }

    private static int trackedMapId = -1;
    private static int positionX;
    private static int positionY;
    private static bool hasPosition;
    private static readonly Queue<MapEdge> pendingConnections = new Queue<MapEdge>();
    private static bool storeHandleRunning;
    private static bool initialized;
    private static RecorderState state;

    public static bool IsRecording => state == RecorderState.Recording;

    public static void Initialize()
    {
        if (initialized)
            return;

        GameEvents.OnSendChat += HandleChat;
        initialized = true;
    }

    public static void Shutdown()
    {
        SetRecording(false);
        if (!initialized)
            return;

        GameEvents.OnSendChat -= HandleChat;
        initialized = false;
    }

    private static bool HandleChat(string text)
    {
        if (string.IsNullOrEmpty(text))
            return false;

        string command = text.Trim();
        bool toggle = string.Equals(command, "storemap", StringComparison.OrdinalIgnoreCase);
        bool start = string.Equals(command, "startstoremap", StringComparison.OrdinalIgnoreCase);
        bool stop = string.Equals(command, "stopstoremap", StringComparison.OrdinalIgnoreCase);
        if (!toggle && !start && !stop)
            return false;

        SetRecording(toggle ? !IsRecording : start);
        GameScr.info1.addInfo(IsRecording ? "Start Store Map" : "Stop Store Map", 0);
        ChatTextField.gI().isShow = false;
        return true;
    }

    private static void SetRecording(bool enabled)
    {
        if (IsRecording == enabled)
            return;

        state = enabled ? RecorderState.Recording : RecorderState.Stopped;
        trackedMapId = -1;
        hasPosition = false;
        NpcStoreChangeMap.Reset();
        if (enabled)
        {
            GameEvents.OnUpdate += RecordCurrentPosition;
            GameEvents.OnConfirmMenu += NpcStoreChangeMap.RecordSelection;
        }
        else
        {
            GameEvents.OnUpdate -= RecordCurrentPosition;
            GameEvents.OnConfirmMenu -= NpcStoreChangeMap.RecordSelection;
        }
    }

    private static void RecordCurrentPosition()
    {
        if (!IsRecording)
            return;

        Char character = Char.myCharz();
        if (character == null)
            return;

        if (character.statusMe == Char.A_DEAD || character.cHP <= 0)
        {
            hasPosition = false;
            NpcStoreChangeMap.Reset();
        }
        else
        {
            RecordMapPosition(character);
        }

        if (pendingConnections.Count > 0 && !storeHandleRunning && ModEntry.Instance != null)
        {
            storeHandleRunning = true;
            ModEntry.Instance.StartCoroutine(FlushPendingConnections());
        }
    }

    private static void RecordMapPosition(Char character)
    {
        int mapId = TileMap.mapID;
        if (mapId < 0)
            return;

        if (trackedMapId < 0)
            trackedMapId = mapId;
        if (mapId != trackedMapId)
            RecordMapChange(mapId);

        positionX = character.cx;
        positionY = character.cy;
        hasPosition = true;
    }

    private static void RecordMapChange(int mapId)
    {
        MapEdge npcEdge = NpcStoreChangeMap.GetMapEdge(trackedMapId, mapId);
        if (npcEdge != null)
            pendingConnections.Enqueue(npcEdge);
        else if (hasPosition)
            pendingConnections.Enqueue(new MapEdge
            {
                currentMapId = trackedMapId, nextMapId = mapId, type = 0,
                x = positionX, y = positionY, npcId = -1
            });

        trackedMapId = mapId;
        hasPosition = false;
    }

    private static IEnumerator FlushPendingConnections()
    {
        List<MapEdge> batch = new List<MapEdge>();
        while (pendingConnections.Count > 0)
        {
            batch.Add(pendingConnections.Dequeue());
            yield return null;
        }

        try
        {
            if (!MapRouteRepository.SaveBatch(batch))
            {
                storeHandleRunning = false;
                yield break;
            }
        }
        catch (IOException exception)
        {
            Requeue(batch);
            MapRouteRepository.ReportWriteError(exception);
            yield break;
        }
        catch (InvalidDataException exception)
        {
            Requeue(batch);
            MapRouteRepository.ReportWriteError(exception);
            yield break;
        }
        catch (UnauthorizedAccessException exception)
        {
            Requeue(batch);
            MapRouteRepository.ReportWriteError(exception);
            yield break;
        }

        storeHandleRunning = false;
    }

    private static void Requeue(List<MapEdge> batch)
    {
        Queue<MapEdge> retry = new Queue<MapEdge>(batch.Count + pendingConnections.Count);
        for (int i = 0; i < batch.Count; i++)
            retry.Enqueue(batch[i]);
        while (pendingConnections.Count > 0)
            retry.Enqueue(pendingConnections.Dequeue());
        while (retry.Count > 0)
            pendingConnections.Enqueue(retry.Dequeue());
        storeHandleRunning = false;
    }
}
