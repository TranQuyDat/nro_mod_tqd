using System.Collections.Generic;

internal static class MapRouteStore
{
    public static readonly List<MapEdge> Edges = new List<MapEdge>();
    public static int EdgeRevision { get; private set; }

    internal static void Replace(IEnumerable<MapEdge> edges)
    {
        Edges.Clear();
        Edges.AddRange(edges);
        EdgeRevision++;
    }
}
