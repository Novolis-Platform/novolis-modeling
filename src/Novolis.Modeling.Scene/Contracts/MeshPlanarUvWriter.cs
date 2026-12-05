using System.Numerics;

namespace Novolis.Modeling;

internal static class MeshPlanarUvWriter
{
    public static void Write(
        Vector2[] uvs,
        int index,
        Vector3 position,
        int uAxis,
        int vAxis,
        float uMin,
        float vMin,
        float uExtent,
        float vExtent)
    {
        var u = MeshAttributeProjection.NormalizeComponent(
            MeshAttributeProjection.Component(position, uAxis), uMin, uExtent);
        var v = MeshAttributeProjection.NormalizeComponent(
            MeshAttributeProjection.Component(position, vAxis), vMin, vExtent);
        uvs[index] = new Vector2(u, v);
    }
}