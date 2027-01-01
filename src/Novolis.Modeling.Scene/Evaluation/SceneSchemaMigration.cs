namespace Novolis.Modeling;

/// <summary>Migrates older .nov3djson and .stagejson documents to the current schema.</summary>
public static class SceneSchemaMigration
{
    public const int CurrentSchemaVersion = 3;

    public static void Apply(SceneDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (document.SchemaVersion < 2)
        {
            // Schema 1 materials remain resolved scalar caches. Recipe ids stay optional.
            document.SchemaVersion = 2;
        }

        if (document.SchemaVersion < 3)
        {
            document.SchemaVersion = CurrentSchemaVersion;
            if (document.IsStage)
            {
                document.Environment ??= new StageEnvironment();
                document.Models ??= [];
            }
        }
    }
}
