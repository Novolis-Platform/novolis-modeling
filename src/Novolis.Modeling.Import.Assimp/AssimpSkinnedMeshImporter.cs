using System.Diagnostics.CodeAnalysis;
using Assimp;
using Novolis.Math.Geometry;

namespace Novolis.Modeling;

/// <summary>
/// Assimp import that preserves bone weights when present (does not use PreTransformVertices,
/// which would destroy the skin). Returns null when the file has no skinned meshes.
/// </summary>
/// <remarks>
/// Org coverage excludes this type: full skin paths need native Assimp + skinned FBX fixtures
/// (headless CI cannot reliably exercise bone-weight import beyond guard clauses).
/// </remarks>
[ExcludeFromCodeCoverage]
public static class AssimpSkinnedMeshImporter
{
    public static bool TryImport(string path, out AssimpNamedSkinImport? result, MeshImportOptions? options = null)
    {
        result = null;
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (!File.Exists(path))
            return false;

        var skinOptions = AssimpSkinImportPipeline.ForSkinning(options);
        using var ctx = new AssimpContext();
        var scene = ctx.ImportFile(path, AssimpSkinImportPipeline.BuildFlags(skinOptions));
        if (scene is null || !scene.HasMeshes)
            return false;

        if (!AssimpSkinnedSceneBuild.TryMergeBonedMeshes(scene, out var buffers))
            return false;

        var tri = new TriangleMesh(buffers.Vertices, buffers.Indices);
        tri = AssimpMeshImportFraming.Apply(tri, skinOptions);

        result = new AssimpNamedSkinImport
        {
            Mesh = tri,
            VertexWeights = buffers.Weights.Select(static w => w.ToArray()).ToArray(),
        };
        return true;
    }
}
