namespace Novolis.Modeling;

/// <summary>Polyline spline used by Align-to-Spline / Follow.</summary>
public sealed class SplineNode : SceneNode
{
    public SplineNode() => Name = "Spline";

    /// <summary>Local-space points as [x, y, z] triples.</summary>
    public List<float[]> Points { get; set; } = [];

    public bool Closed { get; set; }
}
