namespace Novolis.Modeling;

/// <summary>One keyed value on a scene track.</summary>
public sealed class SceneKeyframe
{
    public float Time { get; set; }
    public float[]? Vector { get; set; }
    public float? Scalar { get; set; }
}
