namespace Novolis.Modeling;

/// <summary>One-way CAD source linked into a scene document.</summary>
public sealed class SceneCadLink
{
    public string Path { get; set; } = "";
    public int Stamp { get; set; }
    public List<Guid> EntityIds { get; set; } = [];
}
