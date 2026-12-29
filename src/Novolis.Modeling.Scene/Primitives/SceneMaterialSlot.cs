namespace Novolis.Modeling;

/// <summary>Face or slot look on a mesh. Recipe ids bind Asset Studio materials.</summary>
public sealed class SceneMaterialSlot
{
    public string Name { get; set; } = "slot";
    public Guid? MaterialId { get; set; }
    public string? RecipeId { get; set; }
    public string? Face { get; set; }
}
