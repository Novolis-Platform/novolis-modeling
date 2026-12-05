using System.Numerics;

namespace Novolis.Modeling;

internal static class EvaluatedMeshOptionalTangents
{
    public static Vector4[]? Create(
        MeshQualityProfile quality,
        Vector3[] vertices,
        int[] indices,
        Vector3[]? normals,
        Vector2[]? uvs) =>
        quality.GenerateTangents && normals is not null && uvs is not null
            ? MeshAttributeGenerator.GenerateTangents(vertices, indices, normals, uvs)
            : null;
}