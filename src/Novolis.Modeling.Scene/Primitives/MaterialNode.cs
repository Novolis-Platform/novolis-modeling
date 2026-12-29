using System.Text.Json.Serialization;

namespace Novolis.Modeling;

public sealed class MaterialNode : SceneNode
{
    public MaterialNode() => Name = "Material";

    public float[] Color { get; set; } = [0.75f, 0.75f, 0.78f];
    public float Roughness { get; set; } = 0.45f;
    public float Metallic { get; set; }
    public float Coat { get; set; }
    public float Sheen { get; set; }
    public float Transmission { get; set; }
    public float Ior { get; set; } = 1.5f;
    public float Alpha { get; set; } = 1f;
    public float GrainMm { get; set; }
    public float ReliefMm { get; set; }
    public float Anisotropy { get; set; }

    /// <summary>Visual recipe id. Scalar fields remain the resolved preview cache.</summary>
    public string? RecipeId { get; set; }

    public string? CoatingRecipeId { get; set; }

    public string? InstanceId { get; set; }

    public Dictionary<string, float>? Overrides { get; set; }
}
