using System.Collections.Generic;

internal static class NpcStoreChangeMap
{
    private static bool hasSelection;
    private static int sourceMapId;
    private static short selectedNpcId;
    private static readonly List<int> selectedOptions = new List<int>();

    public static void RecordSelection(short npcId, sbyte select)
    {
        if (!MapRouteRecorder.IsRecording)
            return;

        int currentMapId = TileMap.mapID;
        if (!hasSelection ||
            selectedNpcId != npcId ||
            sourceMapId != currentMapId)
        {
            Reset();
            hasSelection = true;
            sourceMapId = currentMapId;
            selectedNpcId = npcId;
        }

        selectedOptions.Add(select);
    }

    public static MapEdge GetMapEdge(int currentMapId, int nextMapId)
    {
        if (!MapRouteRecorder.IsRecording ||
            !hasSelection ||
            sourceMapId != currentMapId)
        {
            return null;
        }

        MapEdge edge = new MapEdge
        {
            currentMapId = currentMapId,
            nextMapId = nextMapId,
            type = 1,
            x = 0,
            y = 0,
            npcId = selectedNpcId,
            selectIndices = new List<int>(selectedOptions)
        };

        Reset();
        return edge;
    }

    public static void Reset()
    {
        hasSelection = false;
        sourceMapId = -1;
        selectedNpcId = -1;
        selectedOptions.Clear();
    }
}
