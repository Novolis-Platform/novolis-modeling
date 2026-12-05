using System.Numerics;

namespace Novolis.Modeling;

internal static class MeshPlanarUvBuilder
{
    public static Vector2[] Build(IReadOnlyList<Vector3> vertices)
    {
        var uvs = new Vector2[vertices.Count];
        var bounds = MeshBounds.FromVertices(vertices);
        var size = bounds.Size;
        var (uAxis, vAxis) = MeshAttributeProjection.SelectProjection(size);
        var uMin = MeshAttributeProjection.Component(bounds.Min, uAxis);
        var vMin = MeshAttributeProjection.Component(bounds.Min, vAxis);
        var uExtent = MeshAttributeProjection.Component(size, uAxis);
        var vExtent = MeshAttributeProjection.Component(size, vAxis);

        for (var i = 0; i < vertices.Count; i++)
            MeshPlanarUvWriter.Write(uvs, i, vertices[i], uAxis, vAxis, uMin, vMin, uExtent, vExtent);

        return uvs;
    }
}