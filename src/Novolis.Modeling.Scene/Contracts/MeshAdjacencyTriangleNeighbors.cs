namespace Novolis.Modeling;

internal static class MeshAdjacencyTriangleNeighbors
{
    public static void Link(
        Dictionary<MeshEdge, List<int>> edgeTriangles,
        HashSet<int>[] triangleNeighbors)
    {
        foreach (var triangles in edgeTriangles.Values)
        {
            var ordered = triangles.Distinct().OrderBy(static triangle => triangle).ToArray();
            for (var i = 0; i < ordered.Length; i++)
            {
                for (var j = i + 1; j < ordered.Length; j++)
                {
                    triangleNeighbors[ordered[i]].Add(ordered[j]);
                    triangleNeighbors[ordered[j]].Add(ordered[i]);
                }
            }
        }
    }
}