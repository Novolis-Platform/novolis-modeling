using System.Numerics;

namespace Novolis.Modeling;

/// <summary>Deterministic CPU generation of renderer-neutral mesh attributes.</summary>
public static class MeshAttributeGenerator
{
    public static Vector3[] GenerateNormals(
        IReadOnlyList<Vector3> vertices,
        IReadOnlyList<int> indices)
    {
        ValidateMesh(vertices, indices);
        var normals = new Vector3[vertices.Count];
        for (var triangle = 0; triangle < indices.Count / 3; triangle++)
        {
            var offset = triangle * 3;
            var a = vertices[indices[offset]];
            var b = vertices[indices[offset + 1]];
            var c = vertices[indices[offset + 2]];
            var face = Vector3.Cross(b - a, c - a);
            if (!MeshAttributeMath.IsFinite(face) || face.LengthSquared() <= 1e-20f)
                continue;

            normals[indices[offset]] += face;
            normals[indices[offset + 1]] += face;
            normals[indices[offset + 2]] += face;
        }

        for (var i = 0; i < normals.Length; i++)
            normals[i] = MeshAttributeMath.NormalizeOrDefault(normals[i], Vector3.UnitY);
        return normals;
    }

    public static Vector2[] GeneratePlanarUvs(IReadOnlyList<Vector3> vertices)
    {
        ArgumentNullException.ThrowIfNull(vertices);
        return vertices.Count == 0 ? [] : MeshPlanarUvBuilder.Build(vertices);
    }

    public static Vector2[] GenerateUvs(IReadOnlyList<Vector3> vertices) =>
        GeneratePlanarUvs(vertices);

    public static Vector2[] GenerateUVs(IReadOnlyList<Vector3> vertices) =>
        GeneratePlanarUvs(vertices);

    public static Vector2[] GenerateUvs(
        IReadOnlyList<Vector3> vertices,
        IReadOnlyList<int> indices)
    {
        ArgumentNullException.ThrowIfNull(indices);
        ValidateMesh(vertices, indices);
        return GeneratePlanarUvs(vertices);
    }

    public static Vector2[] GenerateUVs(
        IReadOnlyList<Vector3> vertices,
        IReadOnlyList<int> indices) =>
        GenerateUvs(vertices, indices);

    public static Vector4[] GenerateTangents(
        IReadOnlyList<Vector3> vertices,
        IReadOnlyList<int> indices,
        IReadOnlyList<Vector3> normals,
        IReadOnlyList<Vector2> uvs)
    {
        ValidateMesh(vertices, indices);
        ArgumentNullException.ThrowIfNull(normals);
        ArgumentNullException.ThrowIfNull(uvs);
        if (normals.Count != vertices.Count)
            throw new ArgumentException("Normal count must match vertex count.", nameof(normals));
        if (uvs.Count != vertices.Count)
            throw new ArgumentException("UV count must match vertex count.", nameof(uvs));

        var tangentSums = new Vector3[vertices.Count];
        var bitangentSums = new Vector3[vertices.Count];
        var triangleCount = indices.Count / 3;
        for (var triangle = 0; triangle < triangleCount; triangle++)
            MeshTangentBuilder.AccumulateTriangle(vertices, indices, uvs, triangle, tangentSums, bitangentSums);

        var tangents = new Vector4[vertices.Count];
        for (var i = 0; i < tangents.Length; i++)
            tangents[i] = MeshTangentBuilder.FinalizeTangent(normals[i], tangentSums[i], bitangentSums[i]);

        return tangents;
    }

    public static Vector4[] GenerateTangents(
        IReadOnlyList<Vector3> vertices,
        IReadOnlyList<int> indices)
    {
        var normals = GenerateNormals(vertices, indices);
        var uvs = GeneratePlanarUvs(vertices);
        return GenerateTangents(vertices, indices, normals, uvs);
    }

    public static float[] GenerateCurvature(
        IReadOnlyList<Vector3> vertices,
        IReadOnlyList<int> indices,
        IReadOnlyList<Vector3>? normals = null)
    {
        ValidateMesh(vertices, indices);
        var vertexNormals = normals ?? GenerateNormals(vertices, indices);
        if (vertexNormals.Count != vertices.Count)
            throw new ArgumentException("Normal count must match vertex count.", nameof(normals));

        var sums = new float[vertices.Count];
        var counts = new int[vertices.Count];
        for (var triangle = 0; triangle < indices.Count / 3; triangle++)
        {
            var offset = triangle * 3;
            var i0 = indices[offset];
            var i1 = indices[offset + 1];
            var i2 = indices[offset + 2];
            var face = Vector3.Cross(vertices[i1] - vertices[i0], vertices[i2] - vertices[i0]);
            if (!MeshAttributeMath.IsFinite(face) || face.LengthSquared() <= 1e-20f)
                continue;

            face = Vector3.Normalize(face);
            MeshCurvatureAccumulator.RecordFace(sums, counts, i0, vertexNormals[i0], face);
            MeshCurvatureAccumulator.RecordFace(sums, counts, i1, vertexNormals[i1], face);
            MeshCurvatureAccumulator.RecordFace(sums, counts, i2, vertexNormals[i2], face);
        }

        var curvature = new float[vertices.Count];
        for (var i = 0; i < curvature.Length; i++)
            curvature[i] = counts[i] == 0
                ? 0f
                : System.Math.Clamp(sums[i] / counts[i], 0f, 1f);
        return curvature;
    }

    public static float[] GenerateCavity(IReadOnlyList<float> curvature)
    {
        ArgumentNullException.ThrowIfNull(curvature);
        var cavity = new float[curvature.Count];
        for (var i = 0; i < cavity.Length; i++)
            cavity[i] = float.IsFinite(curvature[i])
                ? System.Math.Clamp(curvature[i], 0f, 1f)
                : 0f;
        return cavity;
    }

    private static void ValidateMesh(
        IReadOnlyList<Vector3> vertices,
        IReadOnlyList<int> indices)
    {
        ArgumentNullException.ThrowIfNull(vertices);
        ArgumentNullException.ThrowIfNull(indices);
        if (indices.Count % 3 != 0)
            throw new ArgumentException("Index count must be a multiple of three.", nameof(indices));
        for (var i = 0; i < indices.Count; i++)
        {
            if (indices[i] < 0 || indices[i] >= vertices.Count)
                throw new ArgumentOutOfRangeException(nameof(indices), $"Index {indices[i]} is outside the vertex array.");
        }
    }

}
