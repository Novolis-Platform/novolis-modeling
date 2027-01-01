namespace Novolis.Modeling;

/// <summary>Authored animation on a node property or a model state channel.</summary>
public sealed class SceneTrack
{
    public Guid NodeId { get; set; }
    public string Channel { get; set; } = "position";

    /// <summary>CAD state channel id when <see cref="Channel"/> is <c>state</c>.</summary>
    public string? StateId { get; set; }

    public List<SceneKeyframe> Keys { get; set; } = [];
}
