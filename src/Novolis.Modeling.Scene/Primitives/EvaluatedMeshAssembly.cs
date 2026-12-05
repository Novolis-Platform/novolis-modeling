using System.Numerics;

namespace Novolis.Modeling;

internal static class EvaluatedMeshAssembly
{
    public static EvaluatedMesh Assemble(
        Guid sourceId,
        Matrix4x4 world,
        MeshQualityProfile quality,
        Vector3[] vertices,
        int[] indices,
        Vector3[]? normals,
        Vector4[]? tangents,
        Vector2[]? uvs,
        int[]? slots,
        float[]? curvature,
        float[]? cavity,
        MeshBounds bounds,
        MeshTopology? topology)
    {
        var attributes = EvaluatedMeshAttributeFlags.Build(
            vertices,
            indices,
            normals,
            tangents,
            uvs,
            slots,
            curvature,
            cavity,
            bounds,
            topology);
        var readiness = MeshReadiness.From(attributes);
        var geometryHash = MeshSemanticHasher.ComputeGeometry(vertices, indices);
        var semanticHash = MeshSemanticHasher.Compute(
            vertices,
            indices,
            normals,
            tangents,
            uvs,
            slots,
            curvature,
            cavity);
        var cacheKey = MeshCacheKey.Create(geometryHash, quality, attributes);
        var metadata = new MeshEvaluationMetadata
        {
            GeometryHash = geometryHash,
            SemanticHash = semanticHash,
            CacheKey = cacheKey,
            Lod = quality.Lod,
            Quality = quality,
        };

        return new EvaluatedMesh
        {
            SourceId = sourceId,
            Vertices = vertices,
            Indices = indices,
            World = world,
            Normals = normals,
            Tangents = tangents,
            UVs = uvs,
            MaterialSlots = slots,
            Curvature = curvature,
            Cavity = cavity,
            Attributes = attributes,
            Topology = topology,
            Bounds = bounds,
            Lod = quality.Lod,
            Quality = quality,
            Readiness = readiness,
            Metadata = metadata,
            SemanticHash = semanticHash,
            GeometryHash = geometryHash,
            CacheKey = cacheKey.Value,
        };
    }
}