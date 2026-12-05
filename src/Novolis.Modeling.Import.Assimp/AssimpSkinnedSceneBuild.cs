using System.Numerics;
using Assimp;
using Novolis.Math.Geometry;

namespace Novolis.Modeling;

internal static class AssimpSkinnedSceneBuild
{
    internal sealed class SkinnedBuffers
    {
        public List<Vector3> Vertices { get; } = new(65_536);
        public List<int> Indices { get; } = new(131_072);
        public List<List<NamedBoneWeight>> Weights { get; } = new(65_536);
    }

    public static bool TryMergeBonedMeshes(Scene scene, out SkinnedBuffers buffers)
    {
        buffers = new SkinnedBuffers();
        if (!scene.Meshes.Any(m => m.HasBones))
            return false;

        foreach (var mesh in scene.Meshes)
        {
            if (!mesh.HasBones)
                continue;
            AppendBonedMesh(mesh, buffers);
        }

        return buffers.Vertices.Count > 0 && buffers.Indices.Count > 0;
    }

    private static void AppendBonedMesh(Mesh mesh, SkinnedBuffers buffers)
    {
        var baseIndex = buffers.Vertices.Count;
        foreach (var v in mesh.Vertices)
        {
            buffers.Vertices.Add(new Vector3(v.X, v.Y, v.Z));
            buffers.Weights.Add([]);
        }

        AssimpSceneTriangleMerge.AppendMeshFaces(mesh, baseIndex, buffers.Indices);
        ApplyBoneWeights(mesh, baseIndex, buffers.Weights);
    }

    private static void ApplyBoneWeights(Mesh mesh, int baseIndex, List<List<NamedBoneWeight>> weights)
    {
        foreach (var bone in mesh.Bones)
        {
            var name = bone.Name ?? "";
            foreach (var vw in bone.VertexWeights)
            {
                var vi = baseIndex + vw.VertexID;
                if ((uint)vi >= (uint)weights.Count)
                    continue;
                weights[vi].Add(new NamedBoneWeight(name, vw.Weight));
            }
        }
    }
}