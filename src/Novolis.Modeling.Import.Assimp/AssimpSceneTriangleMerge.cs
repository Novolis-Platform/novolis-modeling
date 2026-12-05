using System.Numerics;
using Assimp;
using Novolis.Math.Geometry;

namespace Novolis.Modeling;

internal static class AssimpSceneTriangleMerge
{
    public static TriangleMesh MergeSceneMeshes(Scene scene)
    {
        if (scene is null || !scene.HasMeshes)
            throw new InvalidOperationException("Assimp loaded no meshes.");

        var vertices = new List<Vector3>(capacity: 65_536);
        var indices = new List<int>(capacity: 131_072);
        foreach (var mesh in scene.Meshes)
            AppendMesh(mesh, vertices, indices);

        if (vertices.Count == 0 || indices.Count == 0)
            throw new InvalidOperationException("Assimp scene contained no triangle data.");

        return new TriangleMesh(vertices, indices);
    }

    private static void AppendMesh(Mesh mesh, List<Vector3> vertices, List<int> indices)
    {
        var baseIndex = vertices.Count;
        foreach (var v in mesh.Vertices)
            vertices.Add(new Vector3(v.X, v.Y, v.Z));
        AppendMeshFaces(mesh, baseIndex, indices);
    }

    internal static void AppendMeshFaces(Mesh mesh, int baseIndex, List<int> indices)
    {
        for (var fi = 0; fi < mesh.FaceCount; fi++)
        {
            var face = mesh.Faces[fi];
            if (face.IndexCount < 3)
                continue;
            for (var t = 1; t < face.IndexCount - 1; t++)
            {
                indices.Add(baseIndex + face.Indices[0]);
                indices.Add(baseIndex + face.Indices[t]);
                indices.Add(baseIndex + face.Indices[t + 1]);
            }
        }
    }
}