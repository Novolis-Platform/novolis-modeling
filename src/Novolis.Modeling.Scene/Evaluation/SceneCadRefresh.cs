namespace Novolis.Modeling;

/// <summary>
/// Replaces linked CAD tessellation while keeping native dressing, look
/// overrides, lights, cameras, and linked mesh placement.
/// </summary>
public static class SceneCadRefresh
{
    public static SceneDocument Apply(SceneDocument existing, SceneDocument bridged)
    {
        ArgumentNullException.ThrowIfNull(existing);
        ArgumentNullException.ThrowIfNull(bridged);

        var linkedIds = CollectLinkedIds(existing);
        var native = existing.Nodes
            .Where(node => !linkedIds.Contains(node.Id) && !IsLinkedMaterial(existing, node, linkedIds))
            .Select(CloneNode)
            .ToList();

        var placement = existing.Nodes
            .Where(node => linkedIds.Contains(node.Id))
            .ToDictionary(node => node.Id, node => node);

        var lookOverrides = existing.Nodes
            .OfType<MaterialNode>()
            .Where(material => material.Overrides is { Count: > 0 } || material.InstanceId is not null)
            .ToDictionary(material => material.Name, material => material, StringComparer.OrdinalIgnoreCase);

        foreach (var node in bridged.Nodes)
        {
            if (!placement.TryGetValue(node.Id, out var previous))
                continue;
            node.Transform = previous.Transform;
            node.Visible = previous.Visible;
            node.Name = previous.Name;
        }

        foreach (var material in bridged.Nodes.OfType<MaterialNode>())
        {
            if (!lookOverrides.TryGetValue(material.Name, out var previous))
                continue;
            material.Overrides = previous.Overrides;
            material.InstanceId = previous.InstanceId;
            material.RecipeId ??= previous.RecipeId;
            material.CoatingRecipeId ??= previous.CoatingRecipeId;
        }

        var merged = bridged;
        merged.CadLinks = existing.CadLinks ?? bridged.CadLinks;
        foreach (var node in native)
        {
            if (merged.Find(node.Id) is null)
                merged.Nodes.Add(node);
        }

        if (existing.ActiveCameraId is Guid cameraId && merged.Find(cameraId) is CameraNode)
            merged.ActiveCameraId = cameraId;
        SceneKindFolders.Apply(merged);
        merged.SchemaVersion = SceneSchemaMigration.CurrentSchemaVersion;
        merged.ModifiedAt = DateTimeOffset.UtcNow;
        return merged;
    }

    private static HashSet<Guid> CollectLinkedIds(SceneDocument document)
    {
        var ids = new HashSet<Guid>();
        if (document.CadLinks is null)
            return ids;
        foreach (var link in document.CadLinks)
        {
            foreach (var id in link.EntityIds)
                ids.Add(id);
        }

        return ids;
    }

    private static bool IsLinkedMaterial(SceneDocument document, SceneNode node, HashSet<Guid> linkedIds)
    {
        if (node is not MaterialNode)
            return false;
        return document.Nodes.OfType<MeshNode>().Any(mesh =>
            linkedIds.Contains(mesh.Id) && mesh.MaterialId == node.Id);
    }

    private static SceneNode CloneNode(SceneNode node) => node;
}
