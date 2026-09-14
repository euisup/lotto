using Microsoft.EntityFrameworkCore;

namespace lotto;

public static class SchemaInitializer
{
    public static void EnsureLearningSchema()
    {
        using var db = new DatabaseContext();
        db.Database.EnsureCreated();
        db.Database.ExecuteSqlRaw("CREATE TABLE IF NOT EXISTS PatternLearningState (PatternKey TEXT NOT NULL PRIMARY KEY, Occurrences INTEGER NOT NULL DEFAULT 0, EvaluatedPredictions INTEGER NOT NULL DEFAULT 0, HitSum REAL NOT NULL DEFAULT 0, Weight REAL NOT NULL DEFAULT 1, UpdatedAt TEXT NOT NULL)");
        db.Database.ExecuteSqlRaw("CREATE TABLE IF NOT EXISTS PatternLearningCursor (ID INTEGER NOT NULL PRIMARY KEY, LastLearnedDrawNo INTEGER NOT NULL DEFAULT 0, UpdatedAt TEXT NOT NULL)");
        db.Database.ExecuteSqlRaw("CREATE TABLE IF NOT EXISTS PatternTransitionState (ID INTEGER PRIMARY KEY AUTOINCREMENT, FromPattern TEXT NOT NULL, ToPattern TEXT NOT NULL, Occurrences INTEGER NOT NULL DEFAULT 0, Weight REAL NOT NULL DEFAULT 1, UpdatedAt TEXT NOT NULL)");
        AddColumn(db, "TargetDrawNo INTEGER NOT NULL DEFAULT 0");
        AddColumn(db, "Evaluated INTEGER NOT NULL DEFAULT 0");
        AddColumn(db, "Hits INTEGER NOT NULL DEFAULT 0");
        AddColumn(db, "PatternKey TEXT NOT NULL DEFAULT ''");
        AddColumn(db, "PatternScore REAL NOT NULL DEFAULT 0");
    }

    private static void AddColumn(DatabaseContext db, string definition)
    {
        try { db.Database.ExecuteSqlRaw($"ALTER TABLE RecommendedCombo ADD COLUMN {definition}"); }
        catch { }
    }
}
