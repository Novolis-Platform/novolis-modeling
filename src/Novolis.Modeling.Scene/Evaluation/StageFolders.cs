namespace Novolis.Modeling;

/// <summary>Keeps a stage Object Manager in Models / Cameras / Lights / Paths / Effects folders.</summary>
public static class StageFolders
{
    public const string Models = "Models";
    public const string Cameras = "Cameras";
    public const string Lights = "Lights";
    public const string Paths = "Paths";
    public const string Effects = "Effects";

    public static void Apply(SceneDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var root = document.Roots().OfType<GroupNode>().FirstOrDefault();
        if (root is null)
            return;

        var models = EnsureFolder(document, root.Id, Models);
        var cameras = EnsureFolder(document, root.Id, Cameras);
        var lights = EnsureFolder(document, root.Id, Lights);
        var paths = EnsureFolder(document, root.Id, Paths);
        var effects = EnsureFolder(document, root.Id, Effects);
        var modelGroups = ModelGroupIds(document);

        foreach (var node in document.Nodes)
        {
            if (node.Id == root.Id)
                continue;
            if (node.ParentId is { } parentId && document.Find(parentId) is null)
                node.ParentId = root.Id;
        }

        foreach (var camera in document.Nodes.OfType<CameraNode>().Where(node => IsStageLevel(document, node, root.Id, cameras.Id, modelGroups)))
            camera.ParentId = cameras.Id;

        foreach (var light in document.Nodes.OfType<LightNode>().Where(node => IsStageLevel(document, node, root.Id, lights.Id, modelGroups)))
            light.ParentId = lights.Id;

        foreach (var spline in document.Nodes.OfType<SplineNode>().Where(node => IsStageLevel(document, node, root.Id, paths.Id, modelGroups)))
            spline.ParentId = paths.Id;

        foreach (var emitter in document.Nodes.OfType<EmitterNode>().Where(node => IsStageLevel(document, node, root.Id, effects.Id, modelGroups)))
            emitter.ParentId = effects.Id;

        foreach (var model in document.Models ?? [])
        {
            if (document.Find(model.GroupId) is { } group)
                group.ParentId = models.Id;
        }

        document.InvalidateLookups();
    }

    public static GroupNode EnsureFolder(SceneDocument document, Guid rootId, string name)
    {
        var folder = document.Nodes.OfType<GroupNode>().FirstOrDefault(group =>
            group.ParentId == rootId && string.Equals(group.Name, name, StringComparison.Ordinal));
        if (folder is not null)
            return folder;

        folder = new GroupNode { Name = name, ParentId = rootId };
        document.Nodes.Add(folder);
        return folder;
    }

    public static HashSet<Guid> ModelGroupIds(SceneDocument document)
    {
        var ids = new HashSet<Guid>();
        if (document.Models is null)
            return ids;
        foreach (var model in document.Models)
            ids.Add(model.GroupId);
        return ids;
    }

    public static bool IsUnderModel(SceneDocument document, SceneNode node)
    {
        var modelGroups = ModelGroupIds(document);
        var current = node;
        for (var guard = 0; current is not null && guard < 64; guard++)
        {
            if (modelGroups.Contains(current.Id))
                return true;
            current = current.ParentId is { } parentId ? document.Find(parentId) : null;
        }

        return false;
    }

    private static bool IsStageLevel(
        SceneDocument document,
        SceneNode node,
        Guid rootId,
        Guid folderId,
        HashSet<Guid> modelGroups)
    {
        if (IsUnderModel(document, node) || modelGroups.Contains(node.Id))
            return false;
        return node.ParentId == rootId || node.ParentId == folderId || node.ParentId is null;
    }
}
