namespace Novolis.Modeling;

internal static class MeshAdjacencyEdges
{
    public static void Add(Dictionary<MeshEdge, List<int>> edges, MeshEdge edge, int triangle)
    {
        if (!edges.TryGetValue(edge, out var triangles))
            edges[edge] = triangles = [];
        triangles.Add(triangle);
    }
}