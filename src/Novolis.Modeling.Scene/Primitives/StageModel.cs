namespace Novolis.Modeling;

/// <summary>One linked CAD model placed on a stage.</summary>
public sealed class StageModel
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "Model";
    public string Path { get; set; } = "";
    public Guid GroupId { get; set; }
    public int Stamp { get; set; }
    public List<Guid> EntityIds { get; set; } = [];

    /// <summary>Instance overrides of CAD state channels (hatch open, lamp intensity, …).</summary>
    public Dictionary<string, float>? States { get; set; }
}
