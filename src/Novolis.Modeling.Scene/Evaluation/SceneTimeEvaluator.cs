namespace Novolis.Modeling;

/// <summary>Evaluates scene tracks at time <c>t</c>.</summary>
public static class SceneTimeEvaluator
{
    public static void Evaluate(SceneDocument document, float time)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (document.Tracks is not { Count: > 0 })
            return;

        foreach (var track in document.Tracks)
        {
            var node = document.Find(track.NodeId);
            if (node is null || track.Keys.Count == 0)
                continue;
            Apply(node, track, time);
        }
    }

    /// <summary>Which evaluator caches a time sample can dirty.</summary>
    public static SceneTimeImpact Classify(SceneDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var impact = SceneTimeImpact.None;
        if (document.Tracks is not { Count: > 0 })
            return impact;

        foreach (var track in document.Tracks)
        {
            impact |= track.Channel.Trim().ToLowerInvariant() switch
            {
                "visible" => SceneTimeImpact.Mesh,
                "state" => SceneTimeImpact.None,
                "intensity" or "fov" or "roughness" => SceneTimeImpact.Look,
                "position" or "rotation" or "follow" => SceneTimeImpact.World,
                _ => SceneTimeImpact.World,
            };
        }

        return impact;
    }

    public static float Duration(SceneDocument document)
    {
        if (document.Tracks is not { Count: > 0 })
            return 0f;
        return document.Tracks.SelectMany(track => track.Keys).Select(key => key.Time).DefaultIfEmpty(0f).Max();
    }

    /// <summary>Sample a scalar channel, or null when the track has no keys.</summary>
    public static float? SampleScalar(SceneTrack track, float time)
    {
        ArgumentNullException.ThrowIfNull(track);
        if (track.Keys.Count == 0)
            return null;
        var keys = track.Keys.OrderBy(key => key.Time).ToList();
        if (time <= keys[0].Time)
            return keys[0].Scalar;
        if (time >= keys[^1].Time)
            return keys[^1].Scalar;
        for (var i = 0; i < keys.Count - 1; i++)
        {
            var a = keys[i];
            var b = keys[i + 1];
            if (time < a.Time || time > b.Time)
                continue;
            if (a.Scalar is not float sa || b.Scalar is not float sb)
                return a.Scalar ?? b.Scalar;
            var span = System.Math.Max(0.0001f, b.Time - a.Time);
            var u = (time - a.Time) / span;
            return sa + ((sb - sa) * u);
        }

        return keys[^1].Scalar;
    }

    private static void Apply(SceneNode node, SceneTrack track, float time)
    {
        var keys = track.Keys.OrderBy(key => key.Time).ToList();
        if (time <= keys[0].Time)
        {
            Write(node, track.Channel, keys[0]);
            return;
        }

        if (time >= keys[^1].Time)
        {
            Write(node, track.Channel, keys[^1]);
            return;
        }

        for (var i = 0; i < keys.Count - 1; i++)
        {
            var a = keys[i];
            var b = keys[i + 1];
            if (time < a.Time || time > b.Time)
                continue;
            var span = System.Math.Max(0.0001f, b.Time - a.Time);
            var u = (time - a.Time) / span;
            Write(node, track.Channel, Lerp(a, b, u));
            return;
        }
    }

    private static SceneKeyframe Lerp(SceneKeyframe a, SceneKeyframe b, float u)
    {
        float[]? vector = null;
        if (a.Vector is { Length: > 0 } && b.Vector is { Length: > 0 })
        {
            var n = System.Math.Min(a.Vector.Length, b.Vector.Length);
            vector = new float[n];
            for (var i = 0; i < n; i++)
                vector[i] = a.Vector[i] + ((b.Vector[i] - a.Vector[i]) * u);
        }

        float? scalar = null;
        if (a.Scalar is float sa && b.Scalar is float sb)
            scalar = sa + ((sb - sa) * u);

        return new SceneKeyframe { Time = a.Time + ((b.Time - a.Time) * u), Vector = vector, Scalar = scalar };
    }

    private static void Write(SceneNode node, string channel, SceneKeyframe key)
    {
        switch (channel.Trim().ToLowerInvariant())
        {
            case "position" when key.Vector is { Length: >= 3 }:
                node.Transform.Position = [key.Vector[0], key.Vector[1], key.Vector[2]];
                break;
            case "rotation" when key.Vector is { Length: >= 3 }:
                node.Transform.RotationDeg = [key.Vector[0], key.Vector[1], key.Vector[2]];
                break;
            case "scale" when key.Vector is { Length: >= 3 }:
                node.Transform.Scale = [key.Vector[0], key.Vector[1], key.Vector[2]];
                break;
            case "visible" when key.Scalar is float visible:
                node.Visible = visible >= 0.5f;
                break;
            case "intensity" when node is LightNode light && key.Scalar is float intensity:
                light.Intensity = intensity;
                break;
            case "intensity" when node is EmitterNode emitter && key.Scalar is float burn:
                emitter.Intensity = burn;
                break;
            case "fov" when node is CameraNode camera && key.Scalar is float fov:
                camera.FovDeg = fov;
                break;
            case "roughness" when node is MaterialNode material && key.Scalar is float roughness:
                material.Roughness = roughness;
                break;
            case "follow" when key.Scalar is float follow:
                node.FollowOffset = System.Math.Clamp(follow, 0f, 1f);
                break;
            case "state":
                break;
        }
    }
}
