namespace Novolis.Modeling;

/// <summary>Authored scene time on a node property.</summary>
public sealed class SceneTrack
{
    public Guid NodeId { get; set; }
    public string Channel { get; set; } = "position";
    public List<SceneKeyframe> Keys { get; set; } = [];
}
