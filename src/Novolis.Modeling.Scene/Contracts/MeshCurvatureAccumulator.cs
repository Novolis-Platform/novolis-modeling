using System.Numerics;

namespace Novolis.Modeling;

internal static class MeshCurvatureAccumulator
{
    public static void RecordFace(
        float[] sums,
        int[] counts,
        int vertex,
        Vector3 vertexNormal,
        Vector3 faceNormal)
    {
        var normal = MeshAttributeMath.NormalizeOrDefault(vertexNormal, Vector3.UnitY);
        var contribution = (1f - System.Math.Clamp(Vector3.Dot(normal, faceNormal), -1f, 1f)) * 0.5f;
        AddSum(sums, vertex, contribution);
        IncrementCount(counts, vertex);
    }

    private static void AddSum(float[] sums, int vertex, float contribution) =>
        sums[vertex] += contribution;

    private static void IncrementCount(int[] counts, int vertex) =>
        counts[vertex]++;
}