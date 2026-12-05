using System.Numerics;
using Assimp;
using Novolis.Math.Geometry;
using NumericsMatrix = System.Numerics.Matrix4x4;

namespace Novolis.Modeling;

/// <summary>
/// Loads triangle meshes from FBX, OBJ, glTF, and other Assimp formats (native runtime required).
/// Port of Frank.GameEngine.Assets.SceneMeshImporter + SceneLab framing options.
/// </summary>
public static class AssimpMeshImporter
{
    /// <summary>Common extensions Assimp can typically open (not exhaustive).</summary>
    public static readonly string[] CommonExtensions =
    [
        ".fbx", ".obj", ".gltf", ".glb", ".dae", ".3ds", ".blend", ".stl", ".ply",
    ];

    public static TriangleMesh ImportFile(string path, MeshImportOptions? options = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (!File.Exists(path))
            throw new FileNotFoundException("Mesh file not found.", path);

        using var ctx = new AssimpContext();
        var scene = ctx.ImportFile(path, BuildFlags(options));
        return AssimpMeshImportFraming.Apply(AssimpSceneTriangleMerge.MergeSceneMeshes(scene), options ?? new MeshImportOptions());
    }

    /// <summary>
    /// Import from a stream; <paramref name="formatHintExtension"/> must include the dot (e.g. <c>.fbx</c>).
    /// </summary>
    public static TriangleMesh ImportFromStream(Stream stream, string formatHintExtension, MeshImportOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentException.ThrowIfNullOrWhiteSpace(formatHintExtension);
        var ext = formatHintExtension.StartsWith('.') ? formatHintExtension : "." + formatHintExtension;

        using var ctx = new AssimpContext();
        var scene = ctx.ImportFileFromStream(stream, BuildFlags(options), ext);
        return AssimpMeshImportFraming.Apply(AssimpSceneTriangleMerge.MergeSceneMeshes(scene), options ?? new MeshImportOptions());
    }

    public static EditableMesh ImportEditable(string path, MeshImportOptions? options = null) =>
        EditableMesh.FromTriangleMesh(ImportFile(path, options));

    public static EditableMesh ImportEditableFromStream(Stream stream, string formatHintExtension, MeshImportOptions? options = null) =>
        EditableMesh.FromTriangleMesh(ImportFromStream(stream, formatHintExtension, options));

    public static bool IsSupportedExtension(string? pathOrExtension)
    {
        if (string.IsNullOrWhiteSpace(pathOrExtension))
            return false;
        var ext = pathOrExtension.Contains('.')
            ? Path.GetExtension(pathOrExtension)
            : (pathOrExtension.StartsWith('.') ? pathOrExtension : "." + pathOrExtension);
        return CommonExtensions.Any(e => e.Equals(ext, StringComparison.OrdinalIgnoreCase));
    }

    private static PostProcessSteps BuildFlags(MeshImportOptions? options)
    {
        options ??= new MeshImportOptions();
        var flags = PostProcessSteps.Triangulate
                    | PostProcessSteps.JoinIdenticalVertices
                    | PostProcessSteps.ImproveCacheLocality;
        if (options.PreTransformVertices)
            flags |= PostProcessSteps.PreTransformVertices;
        if (options.GenerateNormals)
            flags |= PostProcessSteps.GenerateNormals;
        if (options.OptimizeMeshes)
            flags |= PostProcessSteps.OptimizeMeshes;
        return flags;
    }

}
