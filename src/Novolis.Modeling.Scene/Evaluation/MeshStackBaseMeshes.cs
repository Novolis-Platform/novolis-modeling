using Novolis.Math.Geometry;

namespace Novolis.Modeling;

internal static class MeshStackBaseMeshes
{
    public static Dictionary<Guid, EditableMesh> BuildVisible(SceneDocument document)
    {
        var baseMeshes = new Dictionary<Guid, EditableMesh>();
        foreach (var meshNode in document.Nodes.OfType<MeshNode>())
        {
            if (!document.IsEffectivelyVisible(meshNode))
                continue;
            baseMeshes[meshNode.Id] = PrimitiveMesher.Tessellate(meshNode);
        }

        return baseMeshes;
    }
}