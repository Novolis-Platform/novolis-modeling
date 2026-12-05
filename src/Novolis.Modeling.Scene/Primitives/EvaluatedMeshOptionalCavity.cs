using System.Numerics;

namespace Novolis.Modeling;

internal static class EvaluatedMeshOptionalCavity
{
    public static float[]? Create(
        MeshQualityProfile quality,
        Vector3[] vertices,
        int[] indices,
        Vector3[]? normals,
        float[]? curvature) =>
        quality.GenerateCavity
            ? MeshAttributeGenerator.GenerateCavity(
                curvature ?? MeshAttributeGenerator.GenerateCurvature(vertices, indices, normals))
            : null;
}