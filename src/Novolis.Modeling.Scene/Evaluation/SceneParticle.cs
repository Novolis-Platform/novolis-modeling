using System.Numerics;

namespace Novolis.Modeling;

/// <summary>One evaluated glow sprite in world space.</summary>
public readonly record struct SceneParticle(
    Vector3 Position,
    float Size,
    Vector3 Color,
    float Alpha);
