using System.Numerics;
using Novolis.Math.Geometry;

namespace Novolis.Modeling;

internal static class MeshStackResidualMeshes
{
    public static void AppendUnconsumedBaseMeshes(
        SceneDocument document,
        IReadOnlyDictionary<Guid, Matrix4x4> worlds,
        IReadOnlyDictionary<Guid, EditableMesh> baseMeshes,
        MeshEvaluationOptions? options,
        List<EvaluatedMesh> results,
        HashSet<Guid> consumedAsOperand)
    {
        foreach (var meshId in baseMeshes.Keys)
        {
            if (consumedAsOperand.Contains(meshId))
                continue;

            var stack = MeshStackEvaluator.CollectModifierStack(document, meshId);
            var work = baseMeshes[meshId].Clone();
            foreach (var mod in stack)
                work = MeshStackEvaluator.ApplyModifier(work, mod);

            worlds.TryGetValue(meshId, out var world);
            results.Add(EvaluatedMesh.FromEditable(
                meshId,
                work,
                world,
                options,
                MeshStackEvaluator.MaterialSlotsFor(document, meshId, work.TriangleCount, options)));
        }
    }
}