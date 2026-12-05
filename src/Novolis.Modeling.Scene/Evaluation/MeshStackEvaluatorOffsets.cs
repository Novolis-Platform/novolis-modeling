using System.Numerics;
using Novolis.Math.Geometry;

namespace Novolis.Modeling;

internal static class MeshStackEvaluatorOffsets
{
    internal static Vector3 ClonerOffset(GeneratorNode gen) =>
        new(
            gen.Offset.Length > 0 ? gen.Offset[0] : 0,
            gen.Offset.Length > 1 ? gen.Offset[1] : 0,
            gen.Offset.Length > 2 ? gen.Offset[2] : 0);

    internal static Matrix4x4 SymmetryMirror(string axis) =>
        axis.ToLowerInvariant() switch
        {
            "y" => Matrix4x4.CreateScale(1, -1, 1),
            "z" => Matrix4x4.CreateScale(1, 1, -1),
            _ => Matrix4x4.CreateScale(-1, 1, 1),
        };

    internal static MeshBooleanKind BooleanMeshKind(BooleanKind kind) =>
        kind switch
        {
            BooleanKind.Union => MeshBooleanKind.Union,
            BooleanKind.Intersection => MeshBooleanKind.Intersection,
            _ => MeshBooleanKind.Difference,
        };
}