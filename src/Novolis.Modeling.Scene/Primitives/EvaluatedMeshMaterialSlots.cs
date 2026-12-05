namespace Novolis.Modeling;

internal static class EvaluatedMeshMaterialSlots
{
    public static int[]? Copy(
        MeshQualityProfile quality,
        IReadOnlyList<int>? materialSlots,
        int triangleCount) =>
        quality.IncludeMaterialSlots && materialSlots is not null
            ? EvaluatedMeshMaterialSlotCopy.Copy(materialSlots, triangleCount)
            : null;
}