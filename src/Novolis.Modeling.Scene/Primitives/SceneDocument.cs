using System.Text.Json.Serialization;

namespace Novolis.Modeling;

/// <summary>Authoring document persisted as <c>.nov3djson</c> or a 4D <c>.stage.json</c>. A stage expresses the rendered scene.</summary>
public sealed class SceneDocument
{
    public const string SceneFormat = "novolis.scene";
    public const string StageFormat = "novolis.stage";

    public string Format { get; set; } = SceneFormat;
    public int SchemaVersion { get; set; } = 2;
    public string Name { get; set; } = "Untitled";
    public string? Generator { get; set; }
    public DateTimeOffset? CreatedAt { get; set; }
    public DateTimeOffset? ModifiedAt { get; set; }
    public float UnitScaleMeters { get; set; } = 1f;
    public List<SceneNode> Nodes { get; set; } = [];
    public Guid? ActiveCameraId { get; set; }
    public Guid? SelectionId { get; set; }
    public Dictionary<string, string>? Properties { get; set; }
    public List<SceneCadLink>? CadLinks { get; set; }
    public List<StageModel>? Models { get; set; }
    public StageEnvironment? Environment { get; set; }
    public List<SceneTrack>? Tracks { get; set; }
    public float Duration { get; set; }

    /// <summary>Camera cuts and multicam layouts for the rendered scene.</summary>
    public StageProgram? Program { get; set; }

    /// <summary>Runtime mesh-edit / display state (not written to disk).</summary>
    [JsonIgnore]
    public MeshEditState Edit { get; } = new();

    [JsonIgnore]
    public bool IsStage => string.Equals(Format, StageFormat, StringComparison.Ordinal);

    [JsonIgnore]
    private Dictionary<Guid, SceneNode>? _nodesById;

    [JsonIgnore]
    private Dictionary<Guid, List<SceneNode>>? _childrenByParent;

    [JsonIgnore]
    private List<SceneNode>? _roots;

    [JsonIgnore]
    private int _lookupCount = -1;

    /// <summary>Drops cached id and parent maps after nodes are added, removed, or reparented.</summary>
    public void InvalidateLookups()
    {
        _nodesById = null;
        _childrenByParent = null;
        _roots = null;
        _lookupCount = -1;
    }

    public SceneNode? Find(Guid id)
    {
        EnsureLookups();
        return _nodesById!.TryGetValue(id, out var node) ? node : null;
    }

    public IEnumerable<SceneNode> ChildrenOf(Guid? parentId)
    {
        EnsureLookups();
        if (parentId is null)
            return _roots!;
        return _childrenByParent!.TryGetValue(parentId.Value, out var children) ? children : [];
    }

    private void EnsureLookups()
    {
        if (_nodesById is not null && _lookupCount == Nodes.Count)
            return;

        var byId = new Dictionary<Guid, SceneNode>(Nodes.Count);
        var children = new Dictionary<Guid, List<SceneNode>>();
        var roots = new List<SceneNode>();
        foreach (var node in Nodes)
        {
            byId[node.Id] = node;
            if (node.ParentId is { } parentId)
            {
                if (!children.TryGetValue(parentId, out var list))
                {
                    list = [];
                    children[parentId] = list;
                }

                list.Add(node);
            }
            else
            {
                roots.Add(node);
            }
        }

        _nodesById = byId;
        _childrenByParent = children;
        _roots = roots;
        _lookupCount = Nodes.Count;
    }

    /// <summary>True when this node and every ancestor are visible.</summary>
    public bool IsEffectivelyVisible(SceneNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        var current = node;
        for (var guard = 0; current is not null && guard < 64; guard++)
        {
            if (!current.Visible)
                return false;
            current = current.ParentId is { } parentId ? Find(parentId) : null;
        }

        return true;
    }

    public bool IsEffectivelyVisible(Guid id) =>
        Find(id) is { } node && IsEffectivelyVisible(node);

    public IReadOnlyList<SceneNode> Roots() => ChildrenOf(null).ToList();

    public bool TryRemove(Guid id)
    {
        var node = Find(id);
        if (node is null)
            return false;
        Nodes.Remove(node);
        foreach (var child in Nodes.Where(n => n.ParentId == id).ToList())
            child.ParentId = node.ParentId;
        if (SelectionId == id)
            SelectionId = null;
        if (ActiveCameraId == id)
            ActiveCameraId = null;
        InvalidateLookups();
        return true;
    }

    public static SceneDocument CreateEmpty(string name = "Untitled")
    {
        var doc = new SceneDocument
        {
            Name = name,
            CreatedAt = DateTimeOffset.UtcNow,
            ModifiedAt = DateTimeOffset.UtcNow,
        };
        var root = new GroupNode { Name = "Scene" };
        var camera = new CameraNode
        {
            Name = "Camera",
            ParentId = root.Id,
            Transform = new SceneTransform { Position = [8, 4, 10] },
            Target = [0, 0, 0],
        };
        doc.Nodes.Add(root);
        doc.Nodes.Add(camera);
        doc.ActiveCameraId = camera.Id;
        return doc;
    }

    /// <summary>Empty 4D stage: preview camera, Models / Cameras / Lights / Paths / Effects, sun and ambient.</summary>
    public static SceneDocument CreateStage(string name = "Untitled")
    {
        var doc = new SceneDocument
        {
            Format = StageFormat,
            SchemaVersion = SceneSchemaMigration.CurrentSchemaVersion,
            Name = name,
            CreatedAt = DateTimeOffset.UtcNow,
            ModifiedAt = DateTimeOffset.UtcNow,
            Environment = new StageEnvironment { Skybox = StageSkybox.Space },
            Models = [],
            Program = new StageProgram(),
            Duration = 6f,
        };
        var root = new GroupNode { Name = "Stage" };
        doc.Nodes.Add(root);
        var models = StageFolders.EnsureFolder(doc, root.Id, StageFolders.Models);
        var cameras = StageFolders.EnsureFolder(doc, root.Id, StageFolders.Cameras);
        var lights = StageFolders.EnsureFolder(doc, root.Id, StageFolders.Lights);
        StageFolders.EnsureFolder(doc, root.Id, StageFolders.Paths);
        StageFolders.EnsureFolder(doc, root.Id, StageFolders.Effects);
        _ = models;

        var camera = new CameraNode
        {
            Name = "Camera",
            ParentId = cameras.Id,
            Transform = new SceneTransform { Position = [8, 4, 10] },
            Target = [0, 0, 0],
        };
        var sun = new LightNode
        {
            Name = "Sun",
            ParentId = lights.Id,
            LightKind = LightKind.Infinite,
            Intensity = doc.Environment.SunIntensity,
            Transform = new SceneTransform
            {
                Position =
                [
                    doc.Environment.SunDirection[0] * 40f,
                    doc.Environment.SunDirection[1] * 40f,
                    doc.Environment.SunDirection[2] * 40f,
                ],
                RotationDeg = [-50f, 25f, 0f],
            },
        };
        doc.Nodes.Add(camera);
        doc.Nodes.Add(sun);
        doc.ActiveCameraId = camera.Id;
        return doc;
    }

    /// <summary>Upgrade a mesh scene into a stage without dropping existing nodes.</summary>
    public static SceneDocument EnsureStage(SceneDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        document.Format = StageFormat;
        document.SchemaVersion = SceneSchemaMigration.CurrentSchemaVersion;
        document.Environment ??= new StageEnvironment();
        if (string.IsNullOrWhiteSpace(document.Environment.Skybox))
            document.Environment.Skybox = StageSkybox.Space;
        document.Models ??= [];
        document.Program ??= new StageProgram();
        if (document.Roots().OfType<GroupNode>().FirstOrDefault() is null)
            document.Nodes.Insert(0, new GroupNode { Name = "Stage" });
        StageFolders.Apply(document);
        if (document.ActiveCameraId is null)
        {
            var camera = document.Nodes.OfType<CameraNode>().FirstOrDefault();
            if (camera is not null)
                document.ActiveCameraId = camera.Id;
        }

        return document;
    }

    public StageModel? FindModel(Guid id) => Models?.FirstOrDefault(model => model.Id == id || model.GroupId == id);

    public StageModel? FindModelForNode(Guid nodeId)
    {
        if (Models is null)
            return null;
        var node = Find(nodeId);
        while (node is not null)
        {
            var match = Models.FirstOrDefault(model => model.GroupId == node.Id);
            if (match is not null)
                return match;
            node = node.ParentId is { } parentId ? Find(parentId) : null;
        }

        return null;
    }

    public static SceneDocument CreatePrimitiveStage(string name = "Primitive Stage")
    {
        var doc = BaseShell(name);
        var root = doc.Roots().OfType<GroupNode>().First();
        doc.Nodes.Add(new MeshNode
        {
            Name = "Box",
            ParentId = root.Id,
            Primitive = MeshPrimitiveKind.Box,
            Size = [1, 1, 1],
            Transform = new SceneTransform { Position = [-1.5f, 0.5f, 0] },
        });
        doc.Nodes.Add(new MeshNode
        {
            Name = "Sphere",
            ParentId = root.Id,
            Primitive = MeshPrimitiveKind.Sphere,
            Size = [1, 1, 1],
            Segments = 20,
            Transform = new SceneTransform { Position = [0, 0.6f, 0] },
        });
        doc.Nodes.Add(new MeshNode
        {
            Name = "Cylinder",
            ParentId = root.Id,
            Primitive = MeshPrimitiveKind.Cylinder,
            Size = [0.8f, 1.2f, 0.8f],
            Transform = new SceneTransform { Position = [1.5f, 0.6f, 0] },
        });
        doc.Nodes.Add(new MeshNode
        {
            Name = "Cone",
            ParentId = root.Id,
            Primitive = MeshPrimitiveKind.Cone,
            Size = [0.9f, 1.2f, 0.9f],
            Transform = new SceneTransform { Position = [0, 0.6f, 1.8f] },
        });
        doc.Nodes.Add(new MeshNode
        {
            Name = "Torus",
            ParentId = root.Id,
            Primitive = MeshPrimitiveKind.Torus,
            Size = [1.2f, 1f, 0.8f],
            Segments = 24,
            Transform = new SceneTransform { Position = [0, 0.4f, -1.8f] },
        });
        return doc;
    }

    public static SceneDocument CreateClonerRow(string name = "Array Row")
    {
        var doc = BaseShell(name);
        var root = doc.Roots().OfType<GroupNode>().First();
        var box = new MeshNode
        {
            Name = "Source Box",
            ParentId = root.Id,
            Primitive = MeshPrimitiveKind.Box,
            Size = [0.7f, 0.7f, 0.7f],
            Transform = new SceneTransform { Position = [0, 0.35f, 0] },
        };
        doc.Nodes.Add(box);
        doc.Nodes.Add(new GeneratorNode
        {
            Name = "Array",
            ParentId = root.Id,
            Generator = GeneratorKind.Cloner,
            SourceId = box.Id,
            Count = 5,
            Offset = [1.2f, 0, 0],
        });
        return doc;
    }

    public static SceneDocument CreateBooleCut(string name = "Boolean Cut")
    {
        var doc = BaseShell(name);
        var root = doc.Roots().OfType<GroupNode>().First();
        var target = new MeshNode
        {
            Name = "Target",
            ParentId = root.Id,
            Primitive = MeshPrimitiveKind.Box,
            Size = [2, 1.2f, 2],
            Transform = new SceneTransform { Position = [0, 0.6f, 0] },
        };
        var cutter = new MeshNode
        {
            Name = "Cutter",
            ParentId = root.Id,
            Primitive = MeshPrimitiveKind.Cylinder,
            Size = [1.2f, 2f, 1.2f],
            Transform = new SceneTransform { Position = [0, 0.6f, 0] },
        };
        doc.Nodes.Add(target);
        doc.Nodes.Add(cutter);
        doc.Nodes.Add(new GeneratorNode
        {
            Name = "Boolean Difference",
            ParentId = root.Id,
            Generator = GeneratorKind.Boole,
            TargetId = target.Id,
            CutterId = cutter.Id,
            BooleanKind = BooleanKind.Difference,
        });
        return doc;
    }

    public static SceneDocument CreateLookSetup(string name = "Lights")
    {
        var doc = BaseShell(name);
        doc.Nodes.RemoveAll(n => n is LightNode);
        var root = doc.Roots().OfType<GroupNode>().First();
        doc.Nodes.Add(new MeshNode
        {
            Name = "Subject",
            ParentId = root.Id,
            Primitive = MeshPrimitiveKind.Capsule,
            Size = [0.8f, 1.6f, 0.8f],
            Transform = new SceneTransform { Position = [0, 0.9f, 0] },
        });
        doc.Nodes.Add(new LightNode
        {
            Name = "Key Spot",
            ParentId = root.Id,
            LightKind = LightKind.Spot,
            Intensity = 3.5f,
            ConeAngleDeg = 35f,
            Transform = new SceneTransform { Position = [2, 3, 2], RotationDeg = [35, -30, 0] },
        });
        doc.Nodes.Add(new LightNode
        {
            Name = "Sun",
            ParentId = root.Id,
            LightKind = LightKind.Infinite,
            Intensity = 0.4f,
            Transform = new SceneTransform { RotationDeg = [-45, 20, 0] },
        });
        doc.Nodes.Add(new LightNode
        {
            Name = "Fill Area",
            ParentId = root.Id,
            LightKind = LightKind.Area,
            Intensity = 0.7f,
            AreaSize = [2, 1],
            Transform = new SceneTransform { Position = [-2.5f, 1.5f, 1] },
        });
        return doc;
    }

    public static SceneDocument CreateEditBox(string name = "Edit Box")
    {
        var doc = BaseShell(name);
        var root = doc.Roots().OfType<GroupNode>().First();
        var box = new MeshNode
        {
            Name = "Editable Box",
            ParentId = root.Id,
            Primitive = MeshPrimitiveKind.Box,
            Size = [1.5f, 1.5f, 1.5f],
            Transform = new SceneTransform { Position = [0, 0.75f, 0] },
        };
        var baked = PrimitiveMesher.Tessellate(box);
        MeshEditBake.WriteBaked(box, baked);
        doc.Nodes.Add(box);
        doc.SelectionId = box.Id;
        doc.Edit.EditMeshId = box.Id;
        doc.Edit.Mode = SceneEditMode.Polygon;
        doc.Edit.SelectedFaces.Add(0);
        return doc;
    }

    public static SceneDocument CreatePrimitiveGallery(string name = "Primitive Gallery")
    {
        var doc = BaseShell(name);
        var root = doc.Roots().OfType<GroupNode>().First();
        var kinds = Enum.GetValues<MeshPrimitiveKind>();
        var i = 0;
        foreach (var kind in kinds)
        {
            var col = i % 5;
            var row = i / 5;
            doc.Nodes.Add(new MeshNode
            {
                Name = kind.ToString(),
                ParentId = root.Id,
                Primitive = kind,
                Size = [0.9f, 0.9f, 0.9f],
                Segments = kind == MeshPrimitiveKind.Landscape ? 12 : 16,
                Transform = new SceneTransform
                {
                    Position = [col * 2.2f - 4.4f, 0.5f, row * 2.2f - 2.2f],
                },
            });
            i++;
        }

        return doc;
    }

    // Back-compat aliases
    public static SceneDocument CreateSpotRimSample() => CreateLookSetup("Lights");
    public static SceneDocument CreateMultiLightStudio() => CreateLookSetup("Lights");

    private static SceneDocument BaseShell(string name)
    {
        var doc = new SceneDocument
        {
            Name = name,
            CreatedAt = DateTimeOffset.UtcNow,
            ModifiedAt = DateTimeOffset.UtcNow,
        };
        var root = new GroupNode { Name = "Scene" };
        var cam = new CameraNode
        {
            Name = "Camera",
            ParentId = root.Id,
            Transform = new SceneTransform { Position = [5, 3.5f, 7] },
            Target = [0, 0.5f, 0],
        };
        var key = new LightNode
        {
            Name = "Key",
            ParentId = root.Id,
            LightKind = LightKind.Omni,
            Intensity = 2f,
            Transform = new SceneTransform { Position = [2, 4, 2] },
        };
        var floor = new MeshNode
        {
            Name = "Floor",
            ParentId = root.Id,
            Primitive = MeshPrimitiveKind.Plane,
            Size = [10, 0.05f, 10],
        };
        doc.Nodes.AddRange([root, cam, key, floor]);
        doc.ActiveCameraId = cam.Id;
        return doc;
    }
}
