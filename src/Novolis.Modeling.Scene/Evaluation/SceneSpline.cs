using System.Numerics;

namespace Novolis.Modeling;

/// <summary>Arc-length sampling for scene splines.</summary>
public static class SceneSpline
{
    public static bool TrySample(
        SplineNode spline,
        Matrix4x4 world,
        float offset,
        out Vector3 position,
        out Vector3 tangent)
    {
        position = default;
        tangent = Vector3.UnitZ;
        var points = WorldPoints(spline, world);
        if (points.Count == 0)
            return false;
        if (points.Count == 1)
        {
            position = points[0];
            return true;
        }

        var lengths = SegmentLengths(points, spline.Closed, out var total);
        if (total <= 1e-6f)
        {
            position = points[0];
            return true;
        }

        var distance = System.Math.Clamp(offset, 0f, 1f) * total;
        var walked = 0f;
        var segmentCount = spline.Closed ? points.Count : points.Count - 1;
        for (var i = 0; i < segmentCount; i++)
        {
            var a = points[i];
            var b = points[(i + 1) % points.Count];
            var len = lengths[i];
            if (distance > walked + len && i < segmentCount - 1)
            {
                walked += len;
                continue;
            }

            var u = len <= 1e-6f ? 0f : (distance - walked) / len;
            position = Vector3.Lerp(a, b, System.Math.Clamp(u, 0f, 1f));
            var dir = b - a;
            tangent = dir.LengthSquared() < 1e-10f ? Vector3.UnitZ : Vector3.Normalize(dir);
            return true;
        }

        position = points[^1];
        return true;
    }

    public static List<Vector3> WorldPoints(SplineNode spline, Matrix4x4 world)
    {
        var points = new List<Vector3>();
        foreach (var point in spline.Points)
        {
            if (point is not { Length: >= 3 })
                continue;
            points.Add(Vector3.Transform(new Vector3(point[0], point[1], point[2]), world));
        }

        return points;
    }

    private static float[] SegmentLengths(List<Vector3> points, bool closed, out float total)
    {
        var count = closed ? points.Count : points.Count - 1;
        var lengths = new float[count];
        total = 0f;
        for (var i = 0; i < count; i++)
        {
            lengths[i] = Vector3.Distance(points[i], points[(i + 1) % points.Count]);
            total += lengths[i];
        }

        return lengths;
    }
}
