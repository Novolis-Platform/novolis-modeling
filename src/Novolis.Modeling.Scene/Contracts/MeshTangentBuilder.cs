using System.Numerics;

namespace Novolis.Modeling;

internal static class MeshTangentBuilder
{
    public static void AccumulateTriangle(
        IReadOnlyList<Vector3> vertices,
        IReadOnlyList<int> indices,
        IReadOnlyList<Vector2> uvs,
        int triangle,
        Vector3[] tangentSums,
        Vector3[] bitangentSums)
    {
        var offset = triangle * 3;
        var i0 = indices[offset];
        var i1 = indices[offset + 1];
        var i2 = indices[offset + 2];
        var edge1 = vertices[i1] - vertices[i0];
        var edge2 = vertices[i2] - vertices[i0];
        var uv1 = uvs[i1] - uvs[i0];
        var uv2 = uvs[i2] - uvs[i0];
        var denominator = uv1.X * uv2.Y - uv2.X * uv1.Y;
        if (!float.IsFinite(denominator) || MathF.Abs(denominator) <= 1e-20f)
            return;

        var reciprocal = 1f / denominator;
        var tangent = (edge1 * uv2.Y - edge2 * uv1.Y) * reciprocal;
        var bitangent = (edge2 * uv1.X - edge1 * uv2.X) * reciprocal;
        if (!MeshAttributeMath.IsFinite(tangent) || !MeshAttributeMath.IsFinite(bitangent))
            return;

        MeshTangentAccumulation.AddTangent(tangentSums, i0, tangent);
        MeshTangentAccumulation.AddTangent(tangentSums, i1, tangent);
        MeshTangentAccumulation.AddTangent(tangentSums, i2, tangent);
        MeshTangentAccumulation.AddBitangent(bitangentSums, i0, bitangent);
        MeshTangentAccumulation.AddBitangent(bitangentSums, i1, bitangent);
        MeshTangentAccumulation.AddBitangent(bitangentSums, i2, bitangent);
    }

    public static Vector4 FinalizeTangent(
        Vector3 normalRaw,
        Vector3 tangentSum,
        Vector3 bitangentSum)
    {
        var normal = MeshAttributeMath.NormalizeOrDefault(normalRaw, Vector3.UnitY);
        var tangent = tangentSum - normal * Vector3.Dot(normal, tangentSum);
        tangent = MeshAttributeMath.NormalizeOrDefault(tangent, MeshAttributeMath.Perpendicular(normal));
        var handedness = Vector3.Dot(Vector3.Cross(normal, tangent), bitangentSum) < 0f ? -1f : 1f;
        return new Vector4(tangent, handedness);
    }
}