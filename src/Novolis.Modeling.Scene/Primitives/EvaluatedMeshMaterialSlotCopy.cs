namespace Novolis.Modeling;

internal static class EvaluatedMeshMaterialSlotCopy
{
    public static int[]? Copy(IReadOnlyList<int> materialSlots, int triangleCount)
    {
        ArgumentNullException.ThrowIfNull(materialSlots);
        if (materialSlots.Count != triangleCount)
            return null;

        var copy = materialSlots.ToArray();
        if (copy.Any(static slot => slot < 0))
            throw new ArgumentException("Material slots must be non-negative.", nameof(materialSlots));
        return copy;
    }
}