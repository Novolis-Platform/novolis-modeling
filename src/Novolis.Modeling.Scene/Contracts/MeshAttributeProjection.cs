using System.Numerics;

namespace Novolis.Modeling;

internal static class MeshAttributeProjection
{
    public static (int U, int V) SelectProjection(Vector3 size)
    {
        if (size.Y <= size.X && size.Y <= size.Z)
            return (0, 2);
        if (size.Z <= size.X && size.Z <= size.Y)
            return (0, 1);
        return (1, 2);
    }

    public static float NormalizeComponent(float value, float minimum, float extent) =>
        extent <= 1e-20f
            ? 0.5f
            : System.Math.Clamp((value - minimum) / extent, 0f, 1f);

    public static float Component(Vector3 value, int axis) =>
        axis switch
        {
            0 => value.X,
            1 => value.Y,
            _ => value.Z,
        };
}