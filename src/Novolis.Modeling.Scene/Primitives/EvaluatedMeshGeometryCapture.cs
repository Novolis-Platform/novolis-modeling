using System.Numerics;
using Novolis.Math.Geometry;

namespace Novolis.Modeling;

internal static class EvaluatedMeshGeometryCapture
{
    internal readonly record struct Buffers(Vector3[] Vertices, int[] Indices);

    public static Buffers FromMesh(EditableMesh mesh, MeshLodLevel lod)
    {
        var working = EvaluatedMeshLod.Apply(mesh, lod);
        return new Buffers(working.Vertices.ToArray(), working.Indices.ToArray());
    }
}