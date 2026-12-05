using System.Numerics;

namespace Novolis.Modeling;

internal static class MeshTangentAccumulation
{
    public static void AddTangent(Vector3[] tangentSums, int index, Vector3 tangent) =>
        tangentSums[index] += tangent;

    public static void AddBitangent(Vector3[] bitangentSums, int index, Vector3 bitangent) =>
        bitangentSums[index] += bitangent;
}