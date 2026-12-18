using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

internal static partial class MapRouteRepository
{
    public static bool SaveBatch(List<MapEdge> batch)
    {
        Dictionary<string, MapEdge> updated =
            new Dictionary<string, MapEdge>(connectionIndex);
        for (int i = 0; i < batch.Count; i++)
        {
            MapEdge edge = batch[i];
            updated[edge.currentMapId + "|" + edge.nextMapId] = edge;
        }

        if (!WriteBinaryData(updated))
            return false;

        connectionIndex.Clear();
        foreach (KeyValuePair<string, MapEdge> entry in updated)
            connectionIndex.Add(entry.Key, entry.Value);
        MapRouteStore.Replace(connectionIndex.Values);
        return true;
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
                "[MapRouteRepository] Đã tạo TXT mirror: " + textFilePath +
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
