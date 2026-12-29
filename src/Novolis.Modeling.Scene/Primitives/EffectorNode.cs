namespace Novolis.Modeling;

/// <summary>MoGraph-style effector applied to a parent Array/Cloner.</summary>
public sealed class EffectorNode : SceneNode
{
    public EffectorNode() => Name = "Effector";

    public EffectorKind Effector { get; set; } = EffectorKind.Plain;
    public float Strength { get; set; } = 1f;
    public float[] Position { get; set; } = [0, 0, 0];
    public float[] RotationDeg { get; set; } = [0, 0, 0];
    public float[] Scale { get; set; } = [1, 1, 1];
    public int Seed { get; set; } = 1;
}
