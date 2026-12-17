using Microsoft.EntityFrameworkCore;

namespace FitnessTracker.Data
{
    /// <summary>
    /// Creates the SQLite schema and upgrades databases created by earlier versions of the app.
    /// EnsureCreated never alters an existing table, so columns added later must be added by hand.
    /// </summary>
    public static class DatabaseInitializer
    {
        // Column name -> SQL used to add it to an existing WorkoutEntries table.
        private static readonly (string Column, string AlterSql)[] WorkoutEntryColumns =
        [
            ("ClientId", "ALTER TABLE \"WorkoutEntries\" ADD COLUMN \"ClientId\" TEXT NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000'"),
            ("SyncStatus", "ALTER TABLE \"WorkoutEntries\" ADD COLUMN \"SyncStatus\" INTEGER NOT NULL DEFAULT 0"),
            ("ServerId", "ALTER TABLE \"WorkoutEntries\" ADD COLUMN \"ServerId\" INTEGER NULL"),
            ("SyncError", "ALTER TABLE \"WorkoutEntries\" ADD COLUMN \"SyncError\" TEXT NULL"),
            ("SyncedAtUtc", "ALTER TABLE \"WorkoutEntries\" ADD COLUMN \"SyncedAtUtc\" TEXT NULL"),
            ("PhotoPath", "ALTER TABLE \"WorkoutEntries\" ADD COLUMN \"PhotoPath\" TEXT NULL"),
        ];

        public static void Initialize(FitnessTrackerDbContext context)
        {
            context.Database.EnsureCreated();

            var existing = context.Database
                .SqlQueryRaw<string>("SELECT name AS Value FROM pragma_table_info('WorkoutEntries')")
                .ToList();

            foreach (var statement in GetUpgradeStatements(existing))
            {
                context.Database.ExecuteSqlRaw(statement);
            }
        }

        /// <summary>
        /// Returns the ALTER TABLE statements needed to bring a WorkoutEntries table with the given columns up to
        /// date. Returns nothing if the table does not exist (no columns) or is already current.
        /// </summary>
        public static IReadOnlyList<string> GetUpgradeStatements(IEnumerable<string> existingColumns)
        {
            var present = new HashSet<string>(existingColumns, StringComparer.OrdinalIgnoreCase);

            if (present.Count == 0)
            {
                return [];
            }

            return WorkoutEntryColumns
                .Where(c => !present.Contains(c.Column))
                .Select(c => c.AlterSql)
                .ToList();
        }
    }
}
