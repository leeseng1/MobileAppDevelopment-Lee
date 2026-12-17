using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FitnessTracker.Api.Database;

/// <summary>
/// Lets "dotnet ef migrations add" create the DbContext even while DataSource is "Json". Generating a migration
/// never connects to SQL Server, so this placeholder connection string carries no password.
/// </summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<FitnessDbContext>
{
    public FitnessDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<FitnessDbContext>()
            .UseSqlServer("Server=localhost,1433;Database=FitnessTracker;TrustServerCertificate=True")
            .Options;

        return new FitnessDbContext(options);
    }
}
