using System.Numerics;

namespace Novolis.Modeling;

/// <summary>Applies child effectors to one cloner instance.</summary>
internal static class SceneClonerEffectors
{
    public static Matrix4x4 InstanceMatrix(SceneDocument document, GeneratorNode cloner, int index, int count)
    {
        var matrix = Matrix4x4.Identity;
        foreach (var effector in document.ChildrenOf(cloner.Id).OfType<EffectorNode>())
        {
            if (!document.IsEffectivelyVisible(effector))
                continue;
            matrix = EffectMatrix(effector, index, count) * matrix;
        }

        return matrix;
    }

    private static Matrix4x4 EffectMatrix(EffectorNode effector, int index, int count)
    {
        var strength = System.Math.Clamp(effector.Strength, 0f, 1f);
        var weight = effector.Effector switch
        {
            EffectorKind.Step => count <= 1 ? 1f : index / (float)(count - 1),
            EffectorKind.Random => 1f,
            _ => 1f,
        };

        var position = Read3(effector.Position, 0f);
        var rotation = Read3(effector.RotationDeg, 0f);
        var scale = Read3(effector.Scale, 1f);
        if (effector.Effector == EffectorKind.Random)
        {
            position = new Vector3(
                Signed(effector.Seed, index, 1) * position.X,
                Signed(effector.Seed, index, 2) * position.Y,
                Signed(effector.Seed, index, 3) * position.Z);
            rotation = new Vector3(
                Signed(effector.Seed, index, 4) * rotation.X,
                Signed(effector.Seed, index, 5) * rotation.Y,
                Signed(effector.Seed, index, 6) * rotation.Z);
            scale = new Vector3(
                1f + (Signed(effector.Seed, index, 7) * (scale.X - 1f)),
                1f + (Signed(effector.Seed, index, 8) * (scale.Y - 1f)),
                1f + (Signed(effector.Seed, index, 9) * (scale.Z - 1f)));
        }

        var amount = strength * weight;
        position *= amount;
        rotation *= amount;
        scale = Vector3.Lerp(Vector3.One, scale, amount);

        var t = Matrix4x4.CreateTranslation(position);
        var rx = Matrix4x4.CreateRotationX(rotation.X * MathF.PI / 180f);
        var ry = Matrix4x4.CreateRotationY(rotation.Y * MathF.PI / 180f);
        var rz = Matrix4x4.CreateRotationZ(rotation.Z * MathF.PI / 180f);
        var s = Matrix4x4.CreateScale(scale);
        return s * rx * ry * rz * t;
    }

    private static Vector3 Read3(float[]? values, float fallback) =>
        new(
            values is { Length: > 0 } ? values[0] : fallback,
            values is { Length: > 1 } ? values[1] : fallback,
            values is { Length: > 2 } ? values[2] : fallback);

    private static float Signed(int seed, int index, int channel)
    {
        var hash = HashCode.Combine(seed, index, channel);
        return ((hash & 0xFFFF) / 32767.5f) - 1f;
    }
}
