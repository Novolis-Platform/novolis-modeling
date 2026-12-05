using System.Numerics;
using Novolis.Math.Geometry;
using NumericsMatrix = System.Numerics.Matrix4x4;

namespace Novolis.Modeling;

internal static class AssimpMeshImportFraming
{
    public static TriangleMesh Apply(TriangleMesh mesh, MeshImportOptions options)
    {
        if (options.TargetLengthMeters is null
            && !options.CenterAtOrigin
            && !options.LongestAxisToPositiveZ)
            return mesh;

        var editable = EditableMesh.FromTriangleMesh(mesh);
        var bounds = Bounds(editable);
        if (LongestAxis(bounds) < 1e-6f)
            return mesh;

        var transform = BuildFramingTransform(bounds, options);
        editable.Transform(transform);

        if (options.CenterAtOrigin)
        {
            bounds = Bounds(editable);
            var center = (bounds.Min + bounds.Max) * 0.5f;
            editable.Transform(NumericsMatrix.CreateTranslation(-center));
        }

        return editable.ToTriangleMesh();
    }

    private static (Vector3 Min, Vector3 Max) Bounds(EditableMesh mesh)
    {
        var min = new Vector3(float.MaxValue);
        var max = new Vector3(float.MinValue);
        for (var i = 0; i < mesh.VertexCount; i++)
        {
            var v = mesh.Vertices[i];
            min = Vector3.Min(min, v);
            max = Vector3.Max(max, v);
        }

        return (min, max);
    }

    private static float LongestAxis((Vector3 Min, Vector3 Max) bounds)
    {
        var size = bounds.Max - bounds.Min;
        return MathF.Max(size.X, MathF.Max(size.Y, size.Z));
    }

    private static NumericsMatrix BuildFramingTransform(
        (Vector3 Min, Vector3 Max) bounds,
        MeshImportOptions options)
    {
        var size = bounds.Max - bounds.Min;
        var longest = LongestAxis(bounds);
        var center = (bounds.Min + bounds.Max) * 0.5f;
        var xf = NumericsMatrix.Identity;

        if (options.CenterAtOrigin || options.TargetLengthMeters is not null || options.LongestAxisToPositiveZ)
            xf = NumericsMatrix.CreateTranslation(-center);

        if (options.TargetLengthMeters is > 0f)
            xf *= NumericsMatrix.CreateScale(options.TargetLengthMeters.Value / longest);

        if (options.LongestAxisToPositiveZ)
            xf *= LongestAxisRotation(size);

        return xf;
    }

    private static NumericsMatrix LongestAxisRotation(Vector3 size)
    {
        if (size.X >= size.Y && size.X >= size.Z)
            return NumericsMatrix.CreateRotationY(MathF.PI * 0.5f);
        if (size.Y >= size.X && size.Y >= size.Z)
            return NumericsMatrix.CreateRotationX(-MathF.PI * 0.5f);
        return NumericsMatrix.Identity;
    }
}