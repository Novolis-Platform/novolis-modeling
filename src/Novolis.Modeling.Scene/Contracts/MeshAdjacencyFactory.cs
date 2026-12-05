namespace Novolis.Modeling;

internal static class MeshAdjacencyFactory
{
    public static MeshAdjacency Create(
        int vertexCount,
        IReadOnlyList<int> indices,
        Dictionary<MeshEdge, List<int>> edgeTriangles,
        HashSet<int>[] vertexNeighbors,
        HashSet<int>[] triangleNeighbors)
    {
        var edges = edgeTriangles.Keys.OrderBy(static edge => edge).ToArray();
        var boundaryEdges = ClassifyBoundary(edgeTriangles);
        var nonManifoldEdges = ClassifyNonManifold(edgeTriangles);
        return MeshAdjacency.CreateInternal(
            vertexCount,
            indices.Count / 3,
            edges,
            boundaryEdges,
            nonManifoldEdges,
            vertexNeighbors
                .Select(static neighbors => (IReadOnlyList<int>)neighbors.OrderBy(static value => value).ToArray())
                .ToArray(),
            triangleNeighbors
                .Select(static neighbors => (IReadOnlyList<int>)neighbors.OrderBy(static value => value).ToArray())
                .ToArray());
    }

    private static MeshEdge[] ClassifyBoundary(Dictionary<MeshEdge, List<int>> edgeTriangles) =>
        edgeTriangles
            .Where(static pair => pair.Value.Distinct().Count() == 1)
            .Select(static pair => pair.Key)
            .OrderBy(static edge => edge)
            .ToArray();

    private static MeshEdge[] ClassifyNonManifold(Dictionary<MeshEdge, List<int>> edgeTriangles) =>
        edgeTriangles
            .Where(static pair => pair.Value.Distinct().Count() > 2)
            .Select(static pair => pair.Key)
            .OrderBy(static edge => edge)
            .ToArray();
}