using System.Numerics;

namespace Novolis.Modeling;

/// <summary>
/// Deterministic particle field. The same stage time always yields the same
/// sprites, so seek, play, and export stay aligned.
/// </summary>
public static class SceneParticleField
{
    public static void Evaluate(
        SceneDocument document,
        IReadOnlyDictionary<Guid, Matrix4x4> worlds,
        float time,
        List<SceneParticle> destination)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(worlds);
        ArgumentNullException.ThrowIfNull(destination);
        destination.Clear();
        foreach (var emitter in document.Nodes.OfType<EmitterNode>())
        {
            if (!emitter.Visible || !emitter.Enabled || emitter.Intensity <= 0.001f)
                continue;
            if (!ChainVisible(document, emitter))
                continue;
            var world = worlds.TryGetValue(emitter.Id, out var matrix)
                ? matrix
                : emitter.Transform.ToMatrix();
            var origin = Vector3.Transform(Vector3.Zero, world);
            var local = emitter.Direction is { Length: >= 3 }
                ? new Vector3(emitter.Direction[0], emitter.Direction[1], emitter.Direction[2])
                : -Vector3.UnitZ;
            if (local.LengthSquared() < 1e-8f)
                local = -Vector3.UnitZ;
            var direction = Vector3.Normalize(Vector3.TransformNormal(local, world));
            if (direction.LengthSquared() < 1e-8f)
                direction = -Vector3.UnitZ;
            Emit(emitter, origin, direction, time, destination);
        }
    }

    static void Emit(
        EmitterNode emitter,
        Vector3 origin,
        Vector3 direction,
        float time,
        List<SceneParticle> destination)
    {
        var intensity = System.Math.Clamp(emitter.Intensity, 0f, 4f);
        var scale = System.Math.Clamp(emitter.Scale <= 0f ? 1f : emitter.Scale, 0.08f, 4f);
        if (emitter.EmitterKind == EmitterKind.Glow)
        {
            Spray(emitter, origin, direction, time, destination, 14, 0.85f, 0.35f * scale, 0.18f, 0.55f * scale, 1.15f * scale,
                new Vector3(1f, 0.72f, 0.28f), new Vector3(1f, 0.38f, 0.08f), 0.55f * intensity, 11);
            return;
        }

        destination.Add(new SceneParticle(origin, 1.15f * intensity * scale, new Vector3(1f, 0.92f, 0.72f), 0.95f * intensity));
        destination.Add(new SceneParticle(origin + direction * (0.35f * scale), 1.55f * intensity * scale, new Vector3(1f, 0.55f, 0.18f), 0.55f * intensity));
        Spray(emitter, origin, direction, time, destination, 42, 0.22f, 9f * scale, 0.1f, 0.7f * scale, 0.35f * scale,
            new Vector3(1f, 0.98f, 0.9f), new Vector3(0.45f, 0.75f, 1f), 1.15f * intensity, 3);
        Spray(emitter, origin, direction, time, destination, 34, 0.78f, 16f * scale, 0.2f, 0.85f * scale, 2.4f * scale,
            new Vector3(1f, 0.58f, 0.16f), new Vector3(0.25f, 0.48f, 1f), 0.95f * intensity, 7);
        Spray(emitter, origin, direction, time, destination, 18, 0.48f, 22f * scale, 0.3f, 0.12f * scale, 0.06f * scale,
            new Vector3(1f, 0.88f, 0.42f), new Vector3(1f, 0.32f, 0.06f), 0.9f * intensity, 19);
    }

    static void Spray(
        EmitterNode emitter,
        Vector3 origin,
        Vector3 direction,
        float time,
        List<SceneParticle> destination,
        int rate,
        float lifetime,
        float speed,
        float spread,
        float size0,
        float size1,
        Vector3 color0,
        Vector3 color1,
        float alpha,
        int salt)
    {
        var count = System.Math.Min(96, (int)System.Math.Ceiling(rate * lifetime));
        var basis = Basis(direction);
        for (var i = 0; i < count; i++)
        {
            var spawnIndex = (int)System.Math.Floor(time * rate) - i;
            if (spawnIndex < 0)
                continue;
            var age = time - spawnIndex / (float)rate;
            if (age < 0f || age > lifetime)
                continue;
            var u = age / lifetime;
            var yaw = (Hash(emitter.Seed, spawnIndex, salt) - 0.5f) * spread;
            var pitch = (Hash(emitter.Seed, spawnIndex, salt + 1) - 0.5f) * spread;
            var drift = Vector3.Normalize(direction + basis.Right * yaw + basis.Up * pitch);
            var travel = speed * age * (0.82f + 0.36f * Hash(emitter.Seed, spawnIndex, salt + 2));
            var fade = (1f - u) * (1f - u);
            destination.Add(new SceneParticle(
                origin + drift * travel,
                size0 + (size1 - size0) * u,
                Vector3.Lerp(color0, color1, u),
                alpha * fade));
        }
    }

    static (Vector3 Right, Vector3 Up) Basis(Vector3 direction)
    {
        var up = System.Math.Abs(direction.Y) > 0.92f ? Vector3.UnitX : Vector3.UnitY;
        var right = Vector3.Normalize(Vector3.Cross(up, direction));
        if (right.LengthSquared() < 1e-8f)
            right = Vector3.UnitX;
        up = Vector3.Normalize(Vector3.Cross(direction, right));
        return (right, up);
    }

    static bool ChainVisible(SceneDocument document, SceneNode node)
    {
        var current = node;
        for (var guard = 0; current is not null && guard < 64; guard++)
        {
            if (!current.Visible)
                return false;
            current = current.ParentId is { } parentId ? document.Find(parentId) : null;
        }

        return true;
    }

    static float Hash(int seed, int index, int salt)
    {
        unchecked
        {
            var x = (uint)(seed * 747796405 + index * 2891336453 + salt * 277803737);
            x = (x ^ (x >> 16)) * 2246822519u;
            x = (x ^ (x >> 13)) * 3266489917u;
            x ^= x >> 16;
            return (x & 0x00FFFFFFu) / 16777215f;
        }
    }
}
