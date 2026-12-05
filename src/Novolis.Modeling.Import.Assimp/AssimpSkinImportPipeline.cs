using Assimp;

namespace Novolis.Modeling;

internal static class AssimpSkinImportPipeline
{
    public static MeshImportOptions ForSkinning(MeshImportOptions? options)
    {
        options ??= new MeshImportOptions { PreTransformVertices = false, GenerateNormals = true };
        return new MeshImportOptions
        {
            TargetLengthMeters = options.TargetLengthMeters,
            CenterAtOrigin = options.CenterAtOrigin,
            LongestAxisToPositiveZ = options.LongestAxisToPositiveZ,
            PreTransformVertices = false,
            GenerateNormals = options.GenerateNormals,
            OptimizeMeshes = options.OptimizeMeshes,
        };
    }

    public static PostProcessSteps BuildFlags(MeshImportOptions options)
    {
        var flags = PostProcessSteps.Triangulate
                    | PostProcessSteps.JoinIdenticalVertices
                    | PostProcessSteps.LimitBoneWeights
                    | PostProcessSteps.ImproveCacheLocality;
        if (options.GenerateNormals)
            flags |= PostProcessSteps.GenerateNormals;
        if (options.OptimizeMeshes)
            flags |= PostProcessSteps.OptimizeMeshes;
        return flags;
    }
}