namespace Novolis.Modeling;

/// <summary>Deterministic vertex and triangle adjacency for indexed triangle geometry.</summary>
public sealed class MeshAdjacency
{
    private MeshAdjacency(
        int vertexCount,
        int triangleCount,
        IReadOnlyList<MeshEdge> edges,
        IReadOnlyList<MeshEdge> boundaryEdges,
        IReadOnlyList<MeshEdge> nonManifoldEdges,
        IReadOnlyList<IReadOnlyList<int>> vertexNeighbors,
        IReadOnlyList<IReadOnlyList<int>> triangleNeighbors)
    {
        VertexCount = vertexCount;
        TriangleCount = triangleCount;
        Edges = edges;
        BoundaryEdges = boundaryEdges;
        NonManifoldEdges = nonManifoldEdges;
        VertexNeighbors = vertexNeighbors;
        TriangleNeighbors = triangleNeighbors;
    }

    public int VertexCount { get; }

    public int TriangleCount { get; }

    public IReadOnlyList<MeshEdge> Edges { get; }

    public IReadOnlyList<MeshEdge> BoundaryEdges { get; }

    public IReadOnlyList<MeshEdge> NonManifoldEdges { get; }

    public IReadOnlyList<IReadOnlyList<int>> VertexNeighbors { get; }

    public IReadOnlyList<IReadOnlyList<int>> TriangleNeighbors { get; }

    public bool IsClosed => BoundaryEdges.Count == 0 && NonManifoldEdges.Count == 0;

    public static MeshAdjacency Build(int vertexCount, IReadOnlyList<int> indices)
    {
        ArgumentNullException.ThrowIfNull(indices);
        if (vertexCount < 0)
            throw new ArgumentOutOfRangeException(nameof(vertexCount));
        if (indices.Count % 3 != 0)
            throw new ArgumentException("Index count must be a multiple of three.", nameof(indices));

        return MeshAdjacencyBuilder.Build(vertexCount, indices);
    }

    internal static MeshAdjacency CreateInternal(
        int vertexCount,
        int triangleCount,
        IReadOnlyList<MeshEdge> edges,
        IReadOnlyList<MeshEdge> boundaryEdges,
        IReadOnlyList<MeshEdge> nonManifoldEdges,
        IReadOnlyList<IReadOnlyList<int>> vertexNeighbors,
        IReadOnlyList<IReadOnlyList<int>> triangleNeighbors) =>
        new(
            vertexCount,
            triangleCount,
            edges,
            boundaryEdges,
            nonManifoldEdges,
            vertexNeighbors,
            triangleNeighbors);

    public static MeshAdjacency Empty(int vertexCount = 0)
    {
        if (vertexCount < 0)
            throw new ArgumentOutOfRangeException(nameof(vertexCount));

        return Build(vertexCount, Array.Empty<int>());
    }

}
