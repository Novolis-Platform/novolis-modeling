using System.Numerics;
using Novolis.Math.Geometry;

namespace Novolis.Modeling;

/// <summary>Evaluated triangle mesh ready for viewport / further ops.</summary>
public sealed class EvaluatedMesh
{
    public required Guid SourceId { get; init; }
    public required Vector3[] Vertices { get; init; }
    public required int[] Indices { get; init; }
    public required Matrix4x4 World { get; init; }

    /// <summary>Optional per-vertex unit normals.</summary>
    public Vector3[]? Normals { get; init; }

    /// <summary>Optional per-vertex tangent frames; W stores handedness.</summary>
    public Vector4[]? Tangents { get; init; }

    /// <summary>Optional per-vertex first UV channel.</summary>
    public Vector2[]? UVs { get; init; }

    /// <summary>Compatibility spelling for the first UV channel.</summary>
    public Vector2[]? Uvs
    {
        get => UVs;
        init => UVs = value;
    }

    /// <summary>Optional material slot per triangle.</summary>
    public int[]? MaterialSlots { get; init; }

    /// <summary>Compatibility alias for <see cref="MaterialSlots"/>.</summary>
    public int[]? MaterialSlotIndices
    {
        get => MaterialSlots;
        init => MaterialSlots = value;
    }

    /// <summary>Optional normalized per-vertex curvature estimate.</summary>
    public float[]? Curvature { get; init; }

    /// <summary>Optional normalized per-vertex cavity estimate.</summary>
    public float[]? Cavity { get; init; }

    /// <summary>Attributes declared by the evaluation that produced this mesh.</summary>
    public MeshAttributeSet Attributes { get; init; }

    /// <summary>Compatibility alias for <see cref="Attributes"/>.</summary>
    public MeshAttributeSet AttributeSet => Attributes;

    /// <summary>Compatibility alias for <see cref="Attributes"/>.</summary>
    public MeshAttributeSet MeshAttributes => Attributes;

    /// <summary>Optional indexed topology and adjacency.</summary>
    public MeshTopology? Topology { get; init; }

    /// <summary>Adjacency alias for the topology contract.</summary>
    public MeshAdjacency? Adjacency => Topology?.Adjacency;

    /// <summary>Local-space bounds for the evaluated positions.</summary>
    public MeshBounds Bounds { get; init; } = MeshBounds.Empty;

    /// <summary>Selected level of detail.</summary>
    public MeshLodLevel Lod { get; init; } = MeshLodLevel.Base;

    /// <summary>Compatibility alias for <see cref="Lod"/>.</summary>
    public MeshLodLevel LOD => Lod;

    /// <summary>Quality policy used to produce this mesh.</summary>
    public MeshQualityProfile Quality { get; init; } = MeshQualityProfile.Default;

    /// <summary>Compatibility alias for <see cref="Quality"/>.</summary>
    public MeshQualityProfile QualityProfile => Quality;

    /// <summary>Independent geometry and appearance readiness.</summary>
    public MeshReadiness Readiness { get; init; } = MeshReadiness.Empty;

    /// <summary>Deterministic evaluation metadata.</summary>
    public MeshEvaluationMetadata Metadata { get; init; } = MeshEvaluationMetadata.Empty;

    /// <summary>Full semantic hash, including present optional attributes.</summary>
    public string SemanticHash { get; init; } = string.Empty;

    /// <summary>Geometry-only hash used as the stable cache input.</summary>
    public string GeometryHash { get; init; } = string.Empty;

    /// <summary>Deterministic cache identity for this evaluation.</summary>
    public string CacheKey { get; init; } = string.Empty;

    public EditableMesh ToEditableMesh() => new(Vertices, Indices);

    public static EvaluatedMesh FromEditable(
        Guid sourceId,
        EditableMesh mesh,
        Matrix4x4 world,
        MeshEvaluationOptions? options = null,
        IReadOnlyList<int>? materialSlots = null) =>
        EvaluatedMeshPipeline.FromEditable(sourceId, mesh, world, options, materialSlots);

    public static EvaluatedMesh FromEditable(
        Guid sourceId,
        EditableMesh mesh,
        Matrix4x4 world,
        MeshQualityProfile quality,
        IReadOnlyList<int>? materialSlots = null) =>
        FromEditable(
            sourceId,
            mesh,
            world,
            new MeshEvaluationOptions { Quality = quality },
            materialSlots);

}
