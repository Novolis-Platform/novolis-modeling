namespace Novolis.Modeling;

/// <summary>Caches a scene-time sample can dirty.</summary>
[Flags]
public enum SceneTimeImpact
{
    None = 0,
    World = 1,
    Look = 2,
    Mesh = 4,
}
