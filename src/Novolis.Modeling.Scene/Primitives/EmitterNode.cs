namespace Novolis.Modeling;

/// <summary>Stage particle emitter. Engine burn and glow stay on the stage, not in the CAD file.</summary>
public sealed class EmitterNode : SceneNode
{
    public EmitterNode() => Name = "Emitter";

    public EmitterKind EmitterKind { get; set; } = EmitterKind.EngineBurn;
    public float Intensity { get; set; } = 1f;
    public float Scale { get; set; } = 1f;
    public float[] Direction { get; set; } = [0f, 0f, -1f];
    public int Seed { get; set; } = 1;
    public bool Enabled { get; set; } = true;
}
