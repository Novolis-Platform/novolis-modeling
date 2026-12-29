using System.Numerics;
using Novolis.Math.Geometry;

namespace Novolis.Modeling;

internal static class MeshStackGeneratorDispatch
{
    public static void EvaluateVisibleGenerators(
        SceneDocument document,
        IReadOnlyDictionary<Guid, Matrix4x4> worlds,
        IReadOnlyDictionary<Guid, EditableMesh> baseMeshes,
        MeshEvaluationOptions? options,
        List<EvaluatedMesh> results,
        HashSet<Guid> consumedAsOperand)
    {
        foreach (var gen in document.Nodes.OfType<GeneratorNode>().Where(document.IsEffectivelyVisible))
        {
            switch (gen.Generator)
            {
                case GeneratorKind.Cloner:
                    EvaluateCloner(document, worlds, baseMeshes, options, results, consumedAsOperand, gen);
                    break;
                case GeneratorKind.Symmetry:
                    EvaluateSymmetry(document, worlds, baseMeshes, options, results, consumedAsOperand, gen);
                    break;
                case GeneratorKind.Boole:
                    EvaluateBoole(document, worlds, baseMeshes, options, results, consumedAsOperand, gen);
                    break;
            }
        }
    }

    private static void EvaluateCloner(
        SceneDocument document,
        IReadOnlyDictionary<Guid, Matrix4x4> worlds,
        IReadOnlyDictionary<Guid, EditableMesh> baseMeshes,
        MeshEvaluationOptions? options,
        List<EvaluatedMesh> results,
        HashSet<Guid> consumedAsOperand,
        GeneratorNode gen)
    {
        if (gen.SourceId is not { } sid || !baseMeshes.TryGetValue(sid, out var source))
            return;

        worlds.TryGetValue(sid, out var srcWorld);
        var offset = MeshStackEvaluatorOffsets.ClonerOffset(gen);
        var count = System.Math.Max(1, gen.Count);
        for (var i = 0; i < count; i++)
        {
            var instance = source.Clone();
            var effect = SceneClonerEffectors.InstanceMatrix(document, gen, i, count);
            var world = effect * Matrix4x4.CreateTranslation(offset * i) * srcWorld;
            results.Add(EvaluatedMesh.FromEditable(
                gen.Id,
                instance,
                world,
                options,
                MeshStackEvaluator.MaterialSlotsFor(document, sid, instance.TriangleCount, options)));
        }

        consumedAsOperand.Add(sid);
    }

    private static void EvaluateSymmetry(
        SceneDocument document,
        IReadOnlyDictionary<Guid, Matrix4x4> worlds,
        IReadOnlyDictionary<Guid, EditableMesh> baseMeshes,
        MeshEvaluationOptions? options,
        List<EvaluatedMesh> results,
        HashSet<Guid> consumedAsOperand,
        GeneratorNode gen)
    {
        if (gen.SourceId is not { } sid || !baseMeshes.TryGetValue(sid, out var source))
            return;

        worlds.TryGetValue(sid, out var srcWorld);
        results.Add(EvaluatedMesh.FromEditable(
            gen.Id,
            source.Clone(),
            srcWorld,
            options,
            MeshStackEvaluator.MaterialSlotsFor(document, sid, source.TriangleCount, options)));

        var mirror = MeshStackEvaluatorOffsets.SymmetryMirror(gen.Axis);
        var mirrored = source.Clone();
        results.Add(EvaluatedMesh.FromEditable(
            gen.Id,
            mirrored,
            mirror * srcWorld,
            options,
            MeshStackEvaluator.MaterialSlotsFor(document, sid, mirrored.TriangleCount, options)));
        consumedAsOperand.Add(sid);
    }

    private static void EvaluateBoole(
        SceneDocument document,
        IReadOnlyDictionary<Guid, Matrix4x4> worlds,
        IReadOnlyDictionary<Guid, EditableMesh> baseMeshes,
        MeshEvaluationOptions? options,
        List<EvaluatedMesh> results,
        HashSet<Guid> consumedAsOperand,
        GeneratorNode gen)
    {
        var targetId = gen.TargetId ?? gen.SourceId;
        var cutterId = gen.CutterId;
        if (targetId is null || cutterId is null)
            return;
        if (!baseMeshes.TryGetValue(targetId.Value, out var target)
            || !baseMeshes.TryGetValue(cutterId.Value, out var cutter))
            return;

        worlds.TryGetValue(targetId.Value, out var tw);
        worlds.TryGetValue(cutterId.Value, out var cw);
        var left = target.Clone();
        left.Transform(tw);
        var right = cutter.Clone();
        right.Transform(cw);
        var kind = MeshStackEvaluatorOffsets.BooleanMeshKind(gen.BooleanKind);
        var result = MeshBoolean.Apply(left, right, kind);
        results.Add(EvaluatedMesh.FromEditable(
            gen.Id,
            result,
            Matrix4x4.Identity,
            options,
            MeshStackEvaluator.MaterialSlotsFor(document, targetId.Value, result.TriangleCount, options)));
        consumedAsOperand.Add(targetId.Value);
        consumedAsOperand.Add(cutterId.Value);
    }
}