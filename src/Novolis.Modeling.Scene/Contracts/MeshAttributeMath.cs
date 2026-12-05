using System.Numerics;

namespace Novolis.Modeling;

internal static class MeshAttributeMath
{
    public static Vector3 Perpendicular(Vector3 normal)
    {
        var axis = MathF.Abs(normal.Y) < 0.9f ? Vector3.UnitY : Vector3.UnitX;
        return NormalizeOrDefault(Vector3.Cross(axis, normal), Vector3.UnitZ);
    }

    public static Vector3 NormalizeOrDefault(Vector3 value, Vector3 fallback)
    {
        if (!IsFinite(value) || value.LengthSquared() <= 1e-20f)
            return fallback;
        return Vector3.Normalize(value);
    }

    public static bool IsFinite(Vector3 value) =>
        float.IsFinite(value.X) && float.IsFinite(value.Y) && float.IsFinite(value.Z);
}