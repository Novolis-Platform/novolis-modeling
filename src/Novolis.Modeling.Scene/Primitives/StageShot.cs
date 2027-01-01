namespace Novolis.Modeling;

/// <summary>One cut or multicam layout on the scene program.</summary>
public sealed class StageShot
{
    public float Time { get; set; }

    /// <summary>Stage cameras in this shot. One camera is a cut; two or more is multicam.</summary>
    public List<Guid> CameraIds { get; set; } = [];

    /// <summary>Optional layout override: single, stack, or grid. Empty infers from camera count.</summary>
    public string? Layout { get; set; }
}
