using System.Numerics;

namespace Novolis.Modeling;

/// <summary>Places follow-enabled nodes on their target splines.</summary>
public static class SceneSplineFollow
{
    public static void Apply(SceneDocument document, IReadOnlyDictionary<Guid, Matrix4x4> worlds)
    {
        ArgumentNullException.ThrowIfNull(document);
        foreach (var node in document.Nodes)
        {
            if (node.FollowSplineId is not { } splineId)
                continue;
            if (document.Find(splineId) is not SplineNode spline)
                continue;
            if (!document.IsEffectivelyVisible(spline))
                continue;

            worlds.TryGetValue(spline.Id, out var world);
            if (!SceneSpline.TrySample(spline, world, node.FollowOffset, out var position, out var tangent))
                continue;

            node.Transform.Position = [position.X, position.Y, position.Z];
            if (!node.FollowAlign)
                continue;

            var yaw = MathF.Atan2(tangent.X, tangent.Z) * (180f / MathF.PI);
            var pitch = -MathF.Asin(System.Math.Clamp(tangent.Y, -1f, 1f)) * (180f / MathF.PI);
            node.Transform.RotationDeg = [pitch, yaw, 0f];
        }
    }
}
