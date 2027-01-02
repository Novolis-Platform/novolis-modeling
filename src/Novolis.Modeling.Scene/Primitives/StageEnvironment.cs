namespace Novolis.Modeling;

/// <summary>Stage sky, sun, and ambient. Distinct from lights that belong to a model.</summary>
public sealed class StageEnvironment
{
    /// <summary><c>space</c>, <c>studio</c>, or an equirectangular image path. Empty means space.</summary>
    public string? Skybox { get; set; } = StageSkybox.Space;
    public float[] SkyColor { get; set; } = [0.46f, 0.58f, 0.74f];
    public float[] SunDirection { get; set; } = [0.35f, 0.85f, 0.25f];
    public float SunIntensity { get; set; } = 1.2f;
    public float[] AmbientColor { get; set; } = [0.14f, 0.16f, 0.2f];
    public float AmbientIntensity { get; set; } = 1f;
}
