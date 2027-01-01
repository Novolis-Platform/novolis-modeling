using Novolis.Modeling;

namespace Novolis.Modeling.Unit;

public sealed class SceneCombinationTests
{
    [Test]
    public async Task Schema1_materials_remain_resolved_caches()
    {
        var json = """
            {"format":"novolis.scene","schemaVersion":1,"name":"Old","nodes":[{"kind":"material","id":"aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa","name":"Steel","parentId":null,"transform":{"position":[0,0,0],"rotationDeg":[0,0,0],"scale":[1,1,1]},"visible":true,"color":[0.6,0.6,0.6],"roughness":0.3,"metallic":0.9,"coat":0,"sheen":0,"transmission":0,"ior":1.5,"alpha":1}]}
            """;
        var doc = SceneSerializer.Deserialize(json);
        await Assert.That(doc.SchemaVersion).IsEqualTo(3);
        var material = doc.Nodes.OfType<MaterialNode>().Single();
        await Assert.That(material.RecipeId).IsNull();
        await Assert.That(material.Metallic).IsEqualTo(0.9f);
    }

    [Test]
    public async Task Refresh_keeps_native_dressing_and_linked_placement()
    {
        var cadMeshId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        var cadMaterialId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
        var dressingId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");

        var existing = new SceneDocument { Name = "Combined" };
        existing.Nodes.Add(new GroupNode { Name = "Scene" });
        existing.Nodes.Add(new MeshNode
        {
            Id = cadMeshId,
            Name = "Hull",
            Transform = new SceneTransform { Position = [4, 0, 0] },
        });
        existing.Nodes.Add(new MaterialNode
        {
            Id = cadMaterialId,
            Name = "Hull-steel",
            RecipeId = "cad.stock.hull-steel",
            Overrides = new Dictionary<string, float> { ["roughness"] = 0.2f },
        });
        existing.Nodes.OfType<MeshNode>().First().MaterialId = cadMaterialId;
        existing.Nodes.Add(new MeshNode { Id = dressingId, Name = "Cable" });
        existing.CadLinks =
        [
            new SceneCadLink { Path = "hull.cadjson", Stamp = 1, EntityIds = [cadMeshId] },
        ];

        var bridged = new SceneDocument { Name = "Bridge" };
        bridged.Nodes.Add(new GroupNode { Name = "Scene" });
        bridged.Nodes.Add(new MeshNode { Id = cadMeshId, Name = "Hull", MaterialId = cadMaterialId });
        bridged.Nodes.Add(new MaterialNode
        {
            Id = cadMaterialId,
            Name = "Hull-steel",
            RecipeId = "cad.stock.hull-steel",
            Roughness = 0.4f,
        });
        bridged.CadLinks =
        [
            new SceneCadLink { Path = "hull.cadjson", Stamp = 2, EntityIds = [cadMeshId] },
        ];

        var refreshed = SceneCadRefresh.Apply(existing, bridged);
        await Assert.That(refreshed.Find(dressingId)).IsNotNull();
        await Assert.That(refreshed.Nodes.OfType<MeshNode>().Single(mesh => mesh.Id == cadMeshId).Transform.Position[0]).IsEqualTo(4);
        await Assert.That(refreshed.Nodes.OfType<MaterialNode>().Single(material => material.Name == "Hull-steel").Overrides!["roughness"]).IsEqualTo(0.2f);
    }
}
