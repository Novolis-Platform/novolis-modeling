using Novolis.Math.Geometry;

namespace Novolis.Modeling;

internal static class EvaluatedMeshLod
{
    public static EditableMesh Apply(EditableMesh mesh, MeshLodLevel lod)
    {
        if (lod.TargetTriangleCount <= 0 || mesh.TriangleCount <= lod.TargetTriangleCount)
            return mesh;

        var reduced = Novolis.Math.Geometry.MeshLod.Decimate(
            mesh.ToTriangleMesh(),
            lod.TargetTriangleCount);
        return EditableMesh.FromTriangleMesh(reduced);
    }
}