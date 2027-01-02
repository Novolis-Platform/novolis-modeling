using System.Numerics;

namespace Novolis.Modeling;

/// <summary>Places follow-enabled nodes on a path spline and an optional bank rail.</summary>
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

            Place(document, worlds, node, position, tangent);
        }

        AimLookAtCameras(document);
    }

    static void AimLookAtCameras(SceneDocument document)
    {
        var worlds = SceneEvaluator.BuildWorldMatrices(document);
        foreach (var camera in document.Nodes.OfType<CameraNode>())
        {
            if (camera.FollowLookAtId is not { } lookAtId)
                continue;
            if (!worlds.TryGetValue(lookAtId, out var world))
                continue;
            var target = Vector3.Transform(Vector3.Zero, world);
            camera.Target = [target.X, target.Y, target.Z];
        }
    }

    static void Place(
        SceneDocument document,
        IReadOnlyDictionary<Guid, Matrix4x4> worlds,
        SceneNode node,
        Vector3 position,
        Vector3 tangent)
    {
        node.Transform.Position = [position.X, position.Y, position.Z];
        if (node is CameraNode camera)
            AimCamera(camera, position, tangent);
        if (!node.FollowAlign && node.FollowRailSplineId is null)
            return;
        node.Transform.RotationDeg = Align(document, worlds, node, position, tangent);
    }

    static float[] Align(
        SceneDocument document,
        IReadOnlyDictionary<Guid, Matrix4x4> worlds,
        SceneNode node,
        Vector3 position,
        Vector3 tangent)
    {
        var forward = tangent.LengthSquared() < 1e-8f ? Vector3.UnitZ : Vector3.Normalize(tangent);
        var up = BankUp(document, worlds, node, position, forward);
        var right = Vector3.Cross(up, forward);
        if (right.LengthSquared() < 1e-8f)
            right = Vector3.UnitX;
        else
            right = Vector3.Normalize(right);
        up = Vector3.Normalize(Vector3.Cross(forward, right));
        return EulerFromBasis(right, up, forward);
    }

    static Vector3 BankUp(
        SceneDocument document,
        IReadOnlyDictionary<Guid, Matrix4x4> worlds,
        SceneNode node,
        Vector3 position,
        Vector3 forward)
    {
        var up = Vector3.UnitY;
        if (node.FollowRailSplineId is { } railId
            && document.Find(railId) is SplineNode rail
            && document.IsEffectivelyVisible(rail))
        {
            worlds.TryGetValue(rail.Id, out var railWorld);
            if (SceneSpline.TrySample(rail, railWorld, node.FollowOffset, out var railPosition, out _))
            {
                var toRail = railPosition - position;
                var bank = toRail - forward * Vector3.Dot(toRail, forward);
                if (bank.LengthSquared() > 1e-8f)
                    up = bank;
            }
        }

        var projected = up - forward * Vector3.Dot(up, forward);
        if (projected.LengthSquared() < 1e-8f)
        {
            projected = Vector3.UnitY - forward * Vector3.Dot(Vector3.UnitY, forward);
            if (projected.LengthSquared() < 1e-8f)
                projected = Vector3.UnitX;
        }

        return Vector3.Normalize(projected);
    }

    static float[] EulerFromBasis(Vector3 right, Vector3 up, Vector3 forward)
    {
        // SceneTransform builds s * Rx * Ry * Rz. Match that order.
        var yaw = MathF.Atan2(forward.X, forward.Z);
        var pitch = -MathF.Asin(System.Math.Clamp(forward.Y, -1f, 1f));
        var cy = MathF.Cos(yaw);
        var sy = MathF.Sin(yaw);
        var unrolledRight = new Vector3(cy, 0f, -sy);
        var roll = MathF.Atan2(Vector3.Dot(right, Vector3.UnitY), Vector3.Dot(right, unrolledRight));
        if (MathF.Abs(forward.Y) > 0.999f)
            roll = MathF.Atan2(right.Y, right.X);
        return
        [
            pitch * (180f / MathF.PI),
            yaw * (180f / MathF.PI),
            roll * (180f / MathF.PI),
        ];
    }

    static void AimCamera(CameraNode camera, Vector3 position, Vector3 tangent)
    {
        var current = new Vector3(camera.Target[0], camera.Target[1], camera.Target[2]);
        var look = current - position;
        var distance = look.Length();
        if (distance < 0.5f)
            distance = 8f;

        if (camera.FollowAlign)
        {
            if (tangent.LengthSquared() < 1e-8f)
                tangent = Vector3.UnitZ;
            else
                tangent = Vector3.Normalize(tangent);
            var target = position + tangent * distance;
            camera.Target = [target.X, target.Y, target.Z];
            return;
        }

        camera.Target = [current.X, current.Y, current.Z];
    }
}
