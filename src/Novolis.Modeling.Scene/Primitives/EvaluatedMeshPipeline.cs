using System.Numerics;
using Novolis.Math.Geometry;

namespace Novolis.Modeling;

internal static class EvaluatedMeshPipeline
{
    public static EvaluatedMesh FromEditable(
        Guid sourceId,
        EditableMesh mesh,
        Matrix4x4 world,
        MeshEvaluationOptions? options,
        IReadOnlyList<int>? materialSlots)
    {
        ArgumentNullException.ThrowIfNull(mesh);
        options ??= MeshEvaluationOptions.Default;
        var quality = options.Quality ?? MeshQualityProfile.Default;
        var geometry = EvaluatedMeshGeometryCapture.FromMesh(mesh, quality.Lod);
        var vertices = geometry.Vertices;
        var indices = geometry.Indices;
        var normals = quality.GenerateNormals
            ? MeshAttributeGenerator.GenerateNormals(vertices, indices)
            : null;
        var uvs = quality.GenerateUvs
            ? MeshAttributeGenerator.GeneratePlanarUvs(vertices)
            : null;
        var tangents = EvaluatedMeshOptionalTangents.Create(quality, vertices, indices, normals, uvs);
        var curvature = quality.GenerateCurvature
            ? MeshAttributeGenerator.GenerateCurvature(vertices, indices, normals)
            : null;
        var cavity = EvaluatedMeshOptionalCavity.Create(quality, vertices, indices, normals, curvature);
        var slots = EvaluatedMeshMaterialSlots.Copy(quality, materialSlots, indices.Length / 3);
        var bounds = MeshBounds.FromVertices(vertices);
        var topology = quality.BuildTopology && quality.BuildAdjacency
            ? MeshTopology.Build(vertices.Length, indices)
            : null;
        return EvaluatedMeshAssembly.Assemble(
            sourceId,
            world,
            quality,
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
    }
}