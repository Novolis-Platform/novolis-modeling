using System.Numerics;

namespace Novolis.Modeling;

internal static class EvaluatedMeshAttributeFlags
{
    public static MeshAttributeSet Build(
        IReadOnlyList<Vector3> vertices,
        IReadOnlyList<int> indices,
        IReadOnlyList<Vector3>? normals,
        IReadOnlyList<Vector4>? tangents,
        IReadOnlyList<Vector2>? uvs,
        IReadOnlyList<int>? materialSlots,
        IReadOnlyList<float>? curvature,
        IReadOnlyList<float>? cavity,
        MeshBounds bounds,
        MeshTopology? topology)
    {
        var flags = MeshAttributeFlags.Positions | MeshAttributeFlags.Indices;
        if (!bounds.IsEmpty)
            flags |= MeshAttributeFlags.Bounds;
        if (normals is not null && normals.Count > 0 && normals.Count == vertices.Count)
            flags |= MeshAttributeFlags.Normals;
        if (tangents is not null && tangents.Count > 0 && tangents.Count == vertices.Count)
            flags |= MeshAttributeFlags.Tangents;
        if (uvs is not null && uvs.Count > 0 && uvs.Count == vertices.Count)
            flags |= MeshAttributeFlags.UV0;
        if (materialSlots is not null && materialSlots.Count > 0 && materialSlots.Count == indices.Count / 3)
            flags |= MeshAttributeFlags.MaterialSlots;
        if (curvature is not null && curvature.Count > 0 && curvature.Count == vertices.Count)
            flags |= MeshAttributeFlags.Curvature;
        if (cavity is not null && cavity.Count > 0 && cavity.Count == vertices.Count)
            flags |= MeshAttributeFlags.Cavity;
        if (topology is not null)
            flags |= MeshAttributeFlags.Topology | MeshAttributeFlags.Adjacency;
        return new MeshAttributeSet(flags);
    }
}