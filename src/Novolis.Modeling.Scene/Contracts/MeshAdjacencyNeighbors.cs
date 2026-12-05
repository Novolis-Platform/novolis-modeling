namespace Novolis.Modeling;

internal static class MeshAdjacencyNeighbors
{
    public static void AddVertexPair(HashSet<int>[] neighbors, int first, int second)
    {
        if (first == second)
            return;
        neighbors[first].Add(second);
        neighbors[second].Add(first);
    }
}