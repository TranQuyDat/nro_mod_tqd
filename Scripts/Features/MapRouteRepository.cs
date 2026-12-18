using BepInEx;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

internal static partial class MapRouteRepository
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

            MapRouteStore.Replace(connectionIndex.Values);

            WriteTextMirrorFromBinary();
            Debug.Log(
                "[MapRouteRepository] Đã nạp " + MapRouteStore.Edges.Count +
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
            "[MapRouteRepository] " + message +
            (exception == null ? string.Empty : " " + exception));
        GameCanvas.startOKDlg(message);
    }

    internal static void ReportWriteError(Exception exception)
    {
        ShowError("Không ghi được file map_data.bin.", exception);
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

}
