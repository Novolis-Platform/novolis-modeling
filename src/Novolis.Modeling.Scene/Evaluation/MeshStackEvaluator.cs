using System.Numerics;
using Novolis.Math.Geometry;

namespace Novolis.Modeling;

/// <summary>Evaluates generators and modifiers into renderable triangle meshes.</summary>
public static class MeshStackEvaluator
{
    public static IReadOnlyList<EvaluatedMesh> EvaluateDocument(
        SceneDocument document,
        IReadOnlyDictionary<Guid, Matrix4x4> worlds,
        MeshEvaluationOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(worlds);

        var baseMeshes = MeshStackBaseMeshes.BuildVisible(document);
        var results = new List<EvaluatedMesh>();
        var consumedAsOperand = new HashSet<Guid>();

        MeshStackGeneratorDispatch.EvaluateVisibleGenerators(
            document, worlds, baseMeshes, options, results, consumedAsOperand);
        MeshStackResidualMeshes.AppendUnconsumedBaseMeshes(
            document, worlds, baseMeshes, options, results, consumedAsOperand);

        return results;
    }

    internal static List<ModifierNode> CollectModifierStack(SceneDocument document, Guid meshId)
    {
        // Modifiers that point at this mesh, ordered by Levels ascending as a simple stack order.
        return document.Nodes.OfType<ModifierNode>()
            .Where(m => document.IsEffectivelyVisible(m) && m.InputId == meshId)
            .OrderBy(m => m.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    internal static EditableMesh ApplyModifier(EditableMesh mesh, ModifierNode mod) =>
        mod.Modifier switch
        {
            ModifierKind.Weld => MeshWeld.Apply(mesh, new WeldOptions(mod.Tolerance)),
            ModifierKind.Optimize => MeshOptimize.Apply(mesh).Mesh,
            ModifierKind.Subdivision => MeshShaping.Subdivide(mesh, mod.Levels <= 0 ? 1 : mod.Levels),
            ModifierKind.Extrude => MeshShaping.Extrude(mesh, mod.Distance),
            ModifierKind.Bevel => MeshShaping.BevelLite(mesh, mod.Distance),
            ModifierKind.Inset => MeshComponentOps.InsetFaces(
                mesh,
                Enumerable.Range(0, mesh.TriangleCount).ToArray(),
                mod.Distance),
            ModifierKind.Dissolve => mesh.Clone(),
            ModifierKind.Knife => MeshComponentOps.Knife(mesh, new Plane(Vector3.UnitY, 0)),
            ModifierKind.Bridge =>
                mesh.FindBoundaryLoops() is { Count: >= 2 } loops && loops[0].Count == loops[1].Count
                    ? MeshBridge.Apply(mesh, loops[0], loops[1])
                    : mesh.Clone(),
            _ => mesh.Clone(),
        };

    internal static int[]? MaterialSlotsFor(
        SceneDocument document,
        Guid sourceId,
        int triangleCount,
        MeshEvaluationOptions? options)
    {
        if (options?.Quality.IncludeMaterialSlots == false)
            return null;
        return document.Find(sourceId) is MeshNode { MaterialId: not null }
            ? Enumerable.Repeat(0, triangleCount).ToArray()
            : null;
    }
}
