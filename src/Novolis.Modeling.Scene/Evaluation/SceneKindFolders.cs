namespace Novolis.Modeling;

/// <summary>Keeps materials, lights, and cameras in Object Manager folders under the scene root.</summary>
public static class SceneKindFolders
{
    public static void Apply(SceneDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var root = document.Roots().OfType<GroupNode>().FirstOrDefault();
        if (root is null)
            return;

        foreach (var node in document.Nodes)
        {
            if (node.Id == root.Id)
                continue;
            if (node.ParentId is { } parentId && document.Find(parentId) is null)
                node.ParentId = root.Id;
        }

        Folderize(document, root.Id, "Materials", node => node is MaterialNode);
        Folderize(document, root.Id, "Lights", node => node is LightNode);
        Folderize(document, root.Id, "Cameras", node => node is CameraNode);
        document.InvalidateLookups();
    }

    private static void Folderize(SceneDocument document, Guid rootId, string name, Func<SceneNode, bool> match)
    {
        var members = document.Nodes.Where(node => match(node) && (node.ParentId == rootId || node.ParentId is null)).ToList();
        if (members.Count == 0)
            return;

        var folder = document.Nodes.OfType<GroupNode>().FirstOrDefault(group =>
            group.ParentId == rootId && string.Equals(group.Name, name, StringComparison.Ordinal));
        if (folder is null)
        {
            folder = new GroupNode { Name = name, ParentId = rootId };
            document.Nodes.Add(folder);
        }

        foreach (var member in members)
            member.ParentId = folder.Id;
    }
}
