using System.Numerics;
using Novolis.Math.Geometry;

namespace Novolis.Modeling;

internal static class MeshFaceExtrusion
{
    public static EditableMesh ExtrudeFaces(EditableMesh mesh, HashSet<int> selected, float distance)
    {
        var result = new EditableMesh();
        for (var i = 0; i < mesh.VertexCount; i++)
            result.AddVertex(mesh.Vertices[i]);

        var vertMap = new Dictionary<int, int>();
        var avg = AccumulateFaceNormals(mesh, selected, result, vertMap);
        DisplaceMappedVertices(mesh, result, vertMap, avg, distance);
        EmitTriangles(mesh, result, selected, vertMap);
        return result;
    }

    private static Vector3 AccumulateFaceNormals(
        EditableMesh mesh,
        HashSet<int> selected,
        EditableMesh result,
        Dictionary<int, int> vertMap)
    {
        var avg = Vector3.Zero;
        var normalCount = 0;
        foreach (var f in selected)
        {
            var i0 = mesh.Indices[f * 3];
            var i1 = mesh.Indices[f * 3 + 1];
            var i2 = mesh.Indices[f * 3 + 2];
            avg += Vector3.Normalize(Vector3.Cross(
                mesh.Vertices[i1] - mesh.Vertices[i0],
                mesh.Vertices[i2] - mesh.Vertices[i0]));
            normalCount++;
            RegisterVertex(mesh, result, vertMap, i0);
            RegisterVertex(mesh, result, vertMap, i1);
            RegisterVertex(mesh, result, vertMap, i2);
        }

        return normalCount > 0 ? Vector3.Normalize(avg / normalCount) : Vector3.UnitY;
    }

    private static void RegisterVertex(
        EditableMesh mesh,
        EditableMesh result,
        Dictionary<int, int> vertMap,
        int old)
    {
        if (vertMap.ContainsKey(old))
            return;
        vertMap[old] = result.AddVertex(mesh.Vertices[old]);
    }

    private static void DisplaceMappedVertices(
        EditableMesh mesh,
        EditableMesh result,
        Dictionary<int, int> vertMap,
        Vector3 avg,
        float distance)
    {
        foreach (var (old, neu) in vertMap)
            result.SetVertex(neu, mesh.Vertices[old] + avg * distance);
    }

    private static void EmitTriangles(
        EditableMesh mesh,
        EditableMesh result,
        HashSet<int> selected,
        Dictionary<int, int> vertMap)
    {
        for (var f = 0; f < mesh.TriangleCount; f++)
        {
            var i0 = mesh.Indices[f * 3];
            var i1 = mesh.Indices[f * 3 + 1];
            var i2 = mesh.Indices[f * 3 + 2];
            if (!selected.Contains(f))
            {
                result.AddTriangle(i0, i1, i2);
                continue;
            }

            var n0 = vertMap[i0];
            var n1 = vertMap[i1];
            var n2 = vertMap[i2];
            result.AddTriangle(n0, n1, n2);
            result.AddTriangle(i0, i1, n1);
            result.AddTriangle(i0, n1, n0);
            result.AddTriangle(i1, i2, n2);
            result.AddTriangle(i1, n2, n1);
            result.AddTriangle(i2, i0, n0);
            result.AddTriangle(i2, n0, n2);
        }
    }
}