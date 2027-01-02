using System.Text.Json.Serialization;

namespace Novolis.Modeling;

/// <summary>Base scene graph node.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(GroupNode), "group")]
[JsonDerivedType(typeof(MeshNode), "mesh")]
[JsonDerivedType(typeof(GeneratorNode), "generator")]
[JsonDerivedType(typeof(ModifierNode), "modifier")]
[JsonDerivedType(typeof(MaterialNode), "material")]
[JsonDerivedType(typeof(LightNode), "light")]
[JsonDerivedType(typeof(CameraNode), "camera")]
[JsonDerivedType(typeof(NullNode), "null")]
[JsonDerivedType(typeof(EffectorNode), "effector")]
[JsonDerivedType(typeof(SplineNode), "spline")]
[JsonDerivedType(typeof(EmitterNode), "emitter")]
public abstract class SceneNode
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "Node";
    public Guid? ParentId { get; set; }
    public SceneTransform Transform { get; set; } = new();
    public bool Visible { get; set; } = true;

    /// <summary>When set, evaluation places this node on the named spline.</summary>
    public Guid? FollowSplineId { get; set; }

    /// <summary>Normalized distance along the follow spline, 0–1.</summary>
    public float FollowOffset { get; set; }

    /// <summary>When true, rotate the node to the spline tangent.</summary>
    public bool FollowAlign { get; set; } = true;

    /// <summary>
    /// Optional second spline. Sampled at the same follow offset, it banks the
    /// node toward the rail the way Cinema 4D Align to Spline uses a rail.
    /// </summary>
    public Guid? FollowRailSplineId { get; set; }
}
