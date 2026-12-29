namespace Novolis.Modeling;

/// <summary>Migrates older .nov3djson documents to the current scene schema.</summary>
public static class SceneSchemaMigration
{
    public const int CurrentSchemaVersion = 2;

    public static void Apply(SceneDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (document.SchemaVersion < 2)
        {
            // Schema 1 materials remain resolved scalar caches. Recipe ids stay optional.
            document.SchemaVersion = CurrentSchemaVersion;
        }
    }
}
