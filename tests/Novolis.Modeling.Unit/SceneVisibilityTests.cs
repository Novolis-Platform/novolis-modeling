using Novolis.Modeling;

namespace Novolis.Modeling.Unit;

public sealed class SceneVisibilityTests
{
    [Test]
    public async Task Hidden_group_hides_descendant_meshes()
    {
        var doc = new SceneDocument { Name = "Visibility" };
        var root = new GroupNode { Name = "Scene" };
        var group = new GroupNode { Name = "Hull", ParentId = root.Id, Visible = false };
        var mesh = new MeshNode { Name = "Plate", ParentId = group.Id };
        doc.Nodes.Add(root);
        doc.Nodes.Add(group);
        doc.Nodes.Add(mesh);

        await Assert.That(doc.IsEffectivelyVisible(mesh)).IsFalse();
        group.Visible = true;
        await Assert.That(doc.IsEffectivelyVisible(mesh)).IsTrue();
    }
}
