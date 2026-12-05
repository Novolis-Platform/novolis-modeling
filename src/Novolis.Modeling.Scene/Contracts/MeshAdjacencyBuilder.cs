namespace Novolis.Modeling;

internal static class MeshAdjacencyBuilder
{
    public static MeshAdjacency Build(int vertexCount, IReadOnlyList<int> indices)
    {
        var vertexNeighbors = Enumerable.Range(0, vertexCount)
            .Select(static _ => new HashSet<int>())
            .ToArray();
        var triangleNeighbors = Enumerable.Range(0, indices.Count / 3)
            .Select(static _ => new HashSet<int>())
            .ToArray();
        var edgeTriangles = new Dictionary<MeshEdge, List<int>>();

        MeshAdjacencyTrianglePass.ScanTriangles(
            vertexCount, indices, vertexNeighbors, edgeTriangles);
        MeshAdjacencyTriangleNeighbors.Link(edgeTriangles, triangleNeighbors);

        return MeshAdjacencyFactory.Create(vertexCount, indices, edgeTriangles, vertexNeighbors, triangleNeighbors);
    }
}