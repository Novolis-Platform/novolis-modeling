namespace Novolis.Modeling;

internal static class MeshAdjacencyTrianglePass
{
    public static void ScanTriangles(
        int vertexCount,
        IReadOnlyList<int> indices,
        HashSet<int>[] vertexNeighbors,
        Dictionary<MeshEdge, List<int>> edgeTriangles)
    {
        for (var triangle = 0; triangle < indices.Count / 3; triangle++)
        {
            var offset = triangle * 3;
            var a = ValidateIndex(indices[offset], vertexCount);
            var b = ValidateIndex(indices[offset + 1], vertexCount);
            var c = ValidateIndex(indices[offset + 2], vertexCount);

            MeshAdjacencyNeighbors.AddVertexPair(vertexNeighbors, a, b);
            MeshAdjacencyNeighbors.AddVertexPair(vertexNeighbors, b, c);
            MeshAdjacencyNeighbors.AddVertexPair(vertexNeighbors, c, a);
            MeshAdjacencyEdges.Add(edgeTriangles, new MeshEdge(a, b), triangle);
            MeshAdjacencyEdges.Add(edgeTriangles, new MeshEdge(b, c), triangle);
            MeshAdjacencyEdges.Add(edgeTriangles, new MeshEdge(c, a), triangle);
        }
    }

    private static int ValidateIndex(int index, int vertexCount)
    {
        if (index < 0 || index >= vertexCount)
            throw new ArgumentOutOfRangeException(nameof(index), $"Index {index} is outside {vertexCount} vertices.");
        return index;
    }
}