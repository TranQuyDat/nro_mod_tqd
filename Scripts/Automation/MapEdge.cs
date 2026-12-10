using System.Collections.Generic;

public class MapEdge
{
    public int currentMapId;
    public int nextMapId;
    public int type; // 0: Waypoint, 1: NPC
    public int x;
    public int y;
    public int npcId;
    public List<int> selectIndices = new List<int>();
}
