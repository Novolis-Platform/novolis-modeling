using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Novolis.Modeling;

/// <summary>Staged evaluator with narrow invalidation.</summary>
public sealed class SceneEvaluator
{
    private SceneDocument? _document;
    private LookCache _cache = new();
    private int _meshGeneration;
    private int _lookGeneration;
    private int _worldGeneration;
    private int _builtMeshGeneration = -1;
    private int _builtLookGeneration = -1;
    private int _builtWorldGeneration = -1;
    private MeshEvaluationOptions _meshOptions = MeshEvaluationOptions.Default;
    private Dictionary<Guid, Matrix4x4> _worlds = [];
    private IReadOnlyList<EvaluatedNode> _meshNodes = [];
    private IReadOnlyList<EvaluatedMesh> _evaluatedMeshes = [];
    private IReadOnlyList<EvaluatedNode> _lights = [];
    private IReadOnlyList<EvaluatedNode> _cameras = [];
    private IReadOnlyList<EvaluatedNode> _materials = [];

    public LookCache Cache => EnsureBuilt();

    /// <summary>World matrices from the last evaluation.</summary>
    public IReadOnlyDictionary<Guid, Matrix4x4> Worlds
    {
        get
        {
            EnsureBuilt();
            return _worlds;
        }
    }

    /// <summary>Advances when mesh topology or tessellation changes.</summary>
    public int MeshGeneration => _meshGeneration;

    /// <summary>Advances when lights/cameras/materials change.</summary>
    public int LookGeneration => _lookGeneration;

    /// <summary>Advances when node transforms change without retessellating meshes.</summary>
    public int WorldGeneration => _worldGeneration;

    /// <summary>Quality and attribute policy used for the next mesh evaluation.</summary>
    public MeshEvaluationOptions MeshOptions
    {
        get => _meshOptions;
        set
        {
            _meshOptions = value ?? throw new ArgumentNullException(nameof(value));
            InvalidateMesh();
        }
    }

    public void Bind(SceneDocument document)
    {
        _document = document ?? throw new ArgumentNullException(nameof(document));
        InvalidateAll();
    }

    /// <summary>Builds the mesh cache on the calling thread.</summary>
    public void Warm() => _ = Cache;

    /// <summary>Installs a cache that was already warmed for the same document.</summary>
    public void Adopt(SceneEvaluator source)
    {
        ArgumentNullException.ThrowIfNull(source);
        _document = source._document;
        _cache = source._cache;
        _meshGeneration = source._meshGeneration;
        _lookGeneration = source._lookGeneration;
        _worldGeneration = source._worldGeneration;
        _builtMeshGeneration = source._builtMeshGeneration;
        _builtLookGeneration = source._builtLookGeneration;
        _builtWorldGeneration = source._builtWorldGeneration;
        _worlds = source._worlds;
        _meshNodes = source._meshNodes;
        _evaluatedMeshes = source._evaluatedMeshes;
        _lights = source._lights;
        _cameras = source._cameras;
        _materials = source._materials;
    }

    public void InvalidateMesh() => _meshGeneration++;

    public void InvalidateLook() => _lookGeneration++;

    /// <summary>Rebuilds world matrices and evaluated node poses without retessellating meshes.</summary>
    public void InvalidateWorlds() => _worldGeneration++;

    public void InvalidateAll()
    {
        _meshGeneration++;
        _lookGeneration++;
        _worldGeneration++;
    }

    public void NotifyNodeChanged(SceneNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        if (node is LightNode or CameraNode or MaterialNode)
            InvalidateLook();
        else
            InvalidateAll();
    }

    private LookCache EnsureBuilt()
    {
        if (_document is null)
            return _cache;

        var meshChanged = _builtMeshGeneration != _meshGeneration;
        var lookChanged = _builtLookGeneration != _lookGeneration;
        var worldChanged = _builtWorldGeneration != _worldGeneration;
        if (!meshChanged && !lookChanged && !worldChanged)
            return _cache;

        if (meshChanged || lookChanged || worldChanged)
        {
            _worlds = BuildWorldMatrices(_document);
            SceneSplineFollow.Apply(_document, _worlds);
            _worlds = BuildWorldMatrices(_document);
        }

        if (meshChanged)
        {
            _meshNodes = EvaluateNodes<MeshNode>(_document, _worlds);
            _evaluatedMeshes = MeshStackEvaluator.EvaluateDocument(
                _document,
                _worlds,
                _meshOptions);
        }
        else if (worldChanged)
        {
            ApplyWorlds(_evaluatedMeshes, _worlds);
            _meshNodes = EvaluateNodes<MeshNode>(_document, _worlds);
        }

        if (meshChanged || lookChanged || worldChanged)
        {
            _lights = EvaluateNodes<LightNode>(_document, _worlds);
            _cameras = EvaluateNodes<CameraNode>(_document, _worlds);
            _materials = EvaluateNodes<MaterialNode>(_document, _worlds);
            _meshNodes ??= [];
        }

        _cache = new LookCache
        {
            Meshes = _meshNodes,
            EvaluatedMeshes = _evaluatedMeshes,
            Lights = _lights,
            Cameras = _cameras,
            Materials = _materials,
            MeshGeneration = _meshGeneration,
            LookGeneration = _lookGeneration,
            WorldGeneration = _worldGeneration,
        };
        _builtMeshGeneration = _meshGeneration;
        _builtLookGeneration = _lookGeneration;
        _builtWorldGeneration = _worldGeneration;
        return _cache;
    }

    private static void ApplyWorlds(
        IReadOnlyList<EvaluatedMesh> meshes,
        IReadOnlyDictionary<Guid, Matrix4x4> worlds)
    {
        foreach (var mesh in meshes)
        {
            if (worlds.TryGetValue(mesh.SourceId, out var world))
                mesh.World = world;
        }
    }

    private static IReadOnlyList<EvaluatedNode> EvaluateNodes<TNode>(
        SceneDocument document,
        IReadOnlyDictionary<Guid, Matrix4x4> worlds)
        where TNode : SceneNode
    {
        var result = new List<EvaluatedNode>();
        foreach (var node in document.Nodes)
        {
            if (node is not TNode ||
                !document.IsEffectivelyVisible(node) ||
                !worlds.TryGetValue(node.Id, out var world))
            {
                continue;
            }

            result.Add(
                new EvaluatedNode
                {
                    Source = node,
                    WorldMatrix = world,
                    WorldPosition = Vector3.Transform(Vector3.Zero, world),
                });
        }

        return result;
    }

    internal static Dictionary<Guid, Matrix4x4> BuildWorldMatrices(SceneDocument doc)
    {
        var local = doc.Nodes.ToDictionary(n => n.Id, n => n.Transform.ToMatrix());
        var world = new Dictionary<Guid, Matrix4x4>();
        var visiting = new HashSet<Guid>();

        Matrix4x4 Resolve(Guid id)
        {
            if (world.TryGetValue(id, out var cached))
                return cached;
            if (!visiting.Add(id))
                return Matrix4x4.Identity;

            var node = doc.Find(id);
            if (node is null)
            {
                visiting.Remove(id);
                return Matrix4x4.Identity;
            }

            var parent = node.ParentId is { } pid ? Resolve(pid) : Matrix4x4.Identity;
            var m = local[id] * parent;
            world[id] = m;
            visiting.Remove(id);
            return m;
        }

        foreach (var n in doc.Nodes)
            Resolve(n.Id);
        return world;
    }
}
