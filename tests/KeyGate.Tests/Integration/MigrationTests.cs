using KeyGate.Repository;
using KeyGate.Tests.Architecture;
using Microsoft.EntityFrameworkCore;

namespace KeyGate.Tests.Integration;

public class MigrationTests
{
    // The SQL Server model and its migrations are inspected offline; no database is touched.
    [Fact(DisplayName = "ARCH-07 the initial migration is versioned and matches the SQL Server model")]
    public void CheckInitialMigration()
    {
        using var context = new DesignTimeDbContextFactory().CreateDbContext([]);

        var migration = Assert.Single(context.Database.GetMigrations());

        Assert.EndsWith("_Initial", migration, StringComparison.Ordinal);
        Assert.False(context.Database.HasPendingModelChanges());
    }

    [Fact(DisplayName = "ARCH-07 no code applies migrations automatically")]
    public void CheckNoAutomaticMigration()
    {
        var source = Path.Combine(RepositoryFiles.Root, "src");

        var offenders = Directory.EnumerateFiles(source, "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Where(file => File.ReadAllText(file) is var text
                && (text.Contains(".Migrate(", StringComparison.Ordinal)
                    || text.Contains(".MigrateAsync(", StringComparison.Ordinal)
                    || text.Contains(".EnsureCreated", StringComparison.Ordinal)))
            .ToArray();

        Assert.Empty(offenders);
    }
}
