using BepInEx;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

internal static class MapRouteStore
{
    private static readonly string filePath =
        Path.Combine(Paths.PluginPath, "map_data.bin");
    private static readonly string textFilePath =
        Path.Combine(Paths.PluginPath, "map_data.txt");

    private const int binaryFormatVersion = 1;
    private const int maxStoredEdges = 100000;
    private const int maxChoicesPerEdge = 10000;

    private static readonly Dictionary<string, MapEdge> connectionIndex =
        new Dictionary<string, MapEdge>();

    private static int trackedMapId = -1;
    private static int positionX;
    private static int positionY;
    private static bool hasPosition;
    private static readonly Queue<MapEdge> pendingConnections = new Queue<MapEdge>();
    private static bool storeHandleRunning;
    private static bool initialized;

    public static bool isStoreMap;
    public static readonly List<MapEdge> Edges = new List<MapEdge>();
    public static int EdgeRevision { get; private set; }

    public static void Initialize()
    {
        if (initialized)
            return;

        GameEvents.OnSendChat += HandleChat;
        initialized = true;
    }

    public static void Shutdown()
    {
        SetStoreMap(false);
        if (!initialized)
            return;

        GameEvents.OnSendChat -= HandleChat;
        initialized = false;
    }

    public static void LoadData()
    {
        try
        {
            if (!File.Exists(filePath))
            {
                ShowError("Không tìm thấy file map_data.bin: " + filePath);
                return;
            }

            MapEdge[] loadedEdges;
            if (!ReadMapEdges(filePath, out loadedEdges))
                return;

            connectionIndex.Clear();
            foreach (MapEdge edge in loadedEdges)
                connectionIndex[edge.currentMapId + "|" + edge.nextMapId] = edge;

            Edges.Clear();
            Edges.AddRange(connectionIndex.Values);
            EdgeRevision++;

            WriteTextMirrorFromBinary();
            Debug.Log(
                "[MapRouteStore] Đã nạp " + Edges.Count +
                " kết nối từ " + filePath);
        }
        catch (IOException exception)
        {
            ShowError("Không đọc được file map_data.bin.", exception);
        }
        catch (UnauthorizedAccessException exception)
        {
            ShowError("Không có quyền đọc file map_data.bin.", exception);
        }
    }

    private static void ShowError(string message, Exception exception = null)
    {
        Debug.LogError(
            "[MapRouteStore] " + message +
            (exception == null ? string.Empty : " " + exception));
        GameCanvas.startOKDlg(message);
    }

    private static bool ReadMapEdges(string path, out MapEdge[] edges)
    {
        edges = null;
        using (FileStream stream = File.OpenRead(path))
        using (BinaryReader reader = new BinaryReader(stream, Encoding.UTF8))
        {
            string magic = Encoding.ASCII.GetString(reader.ReadBytes(4));
            if (magic != "DBMR")
            {
                ShowError("Sai chữ ký file map_data.bin.");
                return false;
            }

            int version = reader.ReadInt32();
            if (version != binaryFormatVersion)
            {
                ShowError("Phiên bản file map_data.bin không được hỗ trợ.");
                return false;
            }

            int edgeCount = reader.ReadInt32();
            if (edgeCount < 0 || edgeCount > maxStoredEdges)
            {
                ShowError("Số kết nối trong map_data.bin không hợp lệ.");
                return false;
            }

            MapEdge[] loadedEdges = new MapEdge[edgeCount];
            for (int i = 0; i < edgeCount; i++)
            {
                MapEdge edge;
                if (!ReadMapEdge(reader, out edge))
                    return false;
                loadedEdges[i] = edge;
            }

            if (stream.Position != stream.Length)
            {
                ShowError("File map_data.bin có dữ liệu thừa.");
                return false;
            }

            edges = loadedEdges;
            return true;
        }
    }

    private static bool ReadMapEdge(BinaryReader reader, out MapEdge edge)
    {
        edge = new MapEdge
        {
            currentMapId = reader.ReadInt32(),
            nextMapId = reader.ReadInt32(),
            type = reader.ReadInt32(),
            x = reader.ReadInt32(),
            y = reader.ReadInt32(),
            npcId = reader.ReadInt32()
        };

        int choiceCount = reader.ReadInt32();
        if (choiceCount < 0 || choiceCount > maxChoicesPerEdge)
        {
            ShowError("Dữ liệu lựa chọn trong map_data.bin không hợp lệ.");
            edge = null;
            return false;
        }

        for (int i = 0; i < choiceCount; i++)
            edge.selectIndices.Add(reader.ReadInt32());

        return true;
    }

    private static bool HandleChat(string text)
    {
        if (string.IsNullOrEmpty(text))
            return false;

        string command = text.Trim();
        bool toggle = string.Equals(
            command, "storemap", StringComparison.OrdinalIgnoreCase);
        bool start = string.Equals(
            command, "startstoremap", StringComparison.OrdinalIgnoreCase);
        bool stop = string.Equals(
            command, "stopstoremap", StringComparison.OrdinalIgnoreCase);

        if (!toggle && !start && !stop)
            return false;

        SetStoreMap(toggle ? !isStoreMap : start);
        GameScr.info1.addInfo(
            isStoreMap ? "Start Store Map" : "Stop Store Map", 0);
        ChatTextField.gI().isShow = false;
        return true;
    }

    private static void SetStoreMap(bool enabled)
    {
        if (isStoreMap == enabled)
            return;

        isStoreMap = enabled;
        trackedMapId = -1;
        hasPosition = false;
        NpcStoreChangeMap.Reset();

        if (enabled)
        {
            GameEvents.OnUpdate += Store;
            GameEvents.OnConfirmMenu += NpcStoreChangeMap.RecordSelection;
        }
        else
        {
            GameEvents.OnUpdate -= Store;
            GameEvents.OnConfirmMenu -= NpcStoreChangeMap.RecordSelection;
        }
    }

    public static void Store()
    {
        if (!isStoreMap)
            return;

        Char character = Char.myCharz();
        if (character == null)
        {
            return;
        }

        if (character.statusMe == Char.A_DEAD || character.cHP <= 0)
        {
            hasPosition = false;
            NpcStoreChangeMap.Reset();
        }
        else
        {
            int currentMapId = TileMap.mapID;
            if (currentMapId >= 0)
            {
                if (trackedMapId < 0)
                    trackedMapId = currentMapId;

                if (currentMapId != trackedMapId)
                {
                    MapEdge npcEdge =
                        NpcStoreChangeMap.GetMapEdge(trackedMapId, currentMapId);

                    if (npcEdge != null)
                    {
                        pendingConnections.Enqueue(npcEdge);
                    }
                    else if (hasPosition)
                    {
                        pendingConnections.Enqueue(new MapEdge
                        {
                            currentMapId = trackedMapId,
                            nextMapId = currentMapId,
                            type = 0,
                            x = positionX,
                            y = positionY,
                            npcId = -1
                        });
                    }

                    trackedMapId = currentMapId;
                    hasPosition = false;
                }

                if (character != null)
                {
                    positionX = character.cx;
                    positionY = character.cy;
                    hasPosition = true;
                }
            }
        }

        if (pendingConnections.Count > 0 && !storeHandleRunning &&
            ModLoader.Instance != null)
        {
            storeHandleRunning = true;
            ModLoader.Instance.StartCoroutine(StoreHandle());
        }
    }

    private static IEnumerator StoreHandle()
    {
        List<MapEdge> batch = new List<MapEdge>();
        while (pendingConnections.Count > 0)
        {
            batch.Add(pendingConnections.Dequeue());
            yield return null;
        }

        Exception writeFailure = null;
        bool writeSucceeded = false;

        try
        {
            Dictionary<string, MapEdge> updatedConnections =
                new Dictionary<string, MapEdge>(connectionIndex);
            foreach (MapEdge edge in batch)
                updatedConnections[edge.currentMapId + "|" + edge.nextMapId] = edge;

            writeSucceeded = WriteBinaryData(updatedConnections);
            if (writeSucceeded)
            {
                connectionIndex.Clear();
                foreach (KeyValuePair<string, MapEdge> entry in updatedConnections)
                    connectionIndex.Add(entry.Key, entry.Value);
            }
        }
        catch (IOException exception)
        {
            writeFailure = exception;
        }
        catch (InvalidDataException exception)
        {
            writeFailure = exception;
        }
        catch (UnauthorizedAccessException exception)
        {
            writeFailure = exception;
        }

        if (writeFailure != null)
        {
            Queue<MapEdge> retryQueue = new Queue<MapEdge>(batch);
            while (pendingConnections.Count > 0)
                retryQueue.Enqueue(pendingConnections.Dequeue());
            while (retryQueue.Count > 0)
                pendingConnections.Enqueue(retryQueue.Dequeue());

            storeHandleRunning = false;
            ShowError(
                "Không ghi được file map_data.bin.", writeFailure);
            yield break;
        }

        if (!writeSucceeded)
        {
            storeHandleRunning = false;
            yield break;
        }

        Edges.Clear();
        Edges.AddRange(connectionIndex.Values);
        EdgeRevision++;

        storeHandleRunning = false;
    }

    private static bool WriteBinaryData(Dictionary<string, MapEdge> connections)
    {
        if (connections.Count > maxStoredEdges)
        {
            ShowError("Quá nhiều kết nối map để ghi.");
            return false;
        }

        foreach (MapEdge edge in connections.Values)
        {
            if (edge == null)
            {
                ShowError("Có kết nối map rỗng, không thể ghi file.");
                return false;
            }

            if (edge.selectIndices != null &&
                edge.selectIndices.Count > maxChoicesPerEdge)
            {
                ShowError("Quá nhiều lựa chọn trong một kết nối map.");
                return false;
            }
        }

        string directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        string temporaryPath = filePath + ".tmp";
        using (FileStream stream = new FileStream(
            temporaryPath, FileMode.Create, FileAccess.Write, FileShare.None))
        using (BinaryWriter writer = new BinaryWriter(stream, Encoding.UTF8))
        {
            writer.Write(Encoding.ASCII.GetBytes("DBMR"));
            writer.Write(binaryFormatVersion);
            writer.Write(connections.Count);

            foreach (MapEdge edge in connections.Values)
            {
                List<int> choices = edge.selectIndices ?? new List<int>();

                writer.Write(edge.currentMapId);
                writer.Write(edge.nextMapId);
                writer.Write(edge.type);
                writer.Write(edge.x);
                writer.Write(edge.y);
                writer.Write(edge.npcId);
                writer.Write(choices.Count);

                foreach (int choice in choices)
                    writer.Write(choice);
            }
        }

        if (File.Exists(filePath))
            File.Replace(temporaryPath, filePath, null);
        else
            File.Move(temporaryPath, filePath);

        WriteTextMirrorFromBinary();
        return true;
    }

    private static void WriteTextMirrorFromBinary()
    {
        try
        {
            string directory = Path.GetDirectoryName(textFilePath);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            MapEdge[] edges;
            if (!ReadMapEdges(filePath, out edges))
                return;

            List<string> lines = new List<string>(edges.Length);
            foreach (MapEdge edge in edges)
            {
                string[] choices = new string[edge.selectIndices.Count];
                for (int choiceIndex = 0; choiceIndex < edge.selectIndices.Count; choiceIndex++)
                    choices[choiceIndex] = edge.selectIndices[choiceIndex].ToString();

                lines.Add(string.Format("{0}|{1}|{2}|{3}|{4}|{5}|{6}",
                    edge.currentMapId,
                    edge.nextMapId,
                    edge.type,
                    edge.x,
                    edge.y,
                    edge.npcId,
                    string.Join(",", choices)));
            }

            string temporaryPath = textFilePath + ".tmp";
            File.WriteAllLines(temporaryPath, lines.ToArray());
            if (File.Exists(textFilePath))
                File.Replace(temporaryPath, textFilePath, null);
            else
                File.Move(temporaryPath, textFilePath);

            Debug.Log(
                "[MapRouteStore] Đã tạo TXT mirror: " + textFilePath +
                " (" + lines.Count + " kết nối)");
        }
        catch (IOException exception)
        {
            ShowError("Không ghi được file map_data.txt.", exception);
        }
        catch (UnauthorizedAccessException exception)
        {
            ShowError("Không có quyền ghi file map_data.txt.", exception);
        }
    }
}
