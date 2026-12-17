using FitnessTracker.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace FitnessTracker.Api.Database;

/// <summary>EF Core model for the SQL Server data source.</summary>
public class FitnessDbContext(DbContextOptions<FitnessDbContext> options) : DbContext(options)
{
    public DbSet<Workout> Workouts => Set<Workout>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Workout>(entity =>
        {
            entity.ToTable("Workouts");
            entity.HasKey(workout => workout.Id);

            entity.Property(workout => workout.ActivityType)
                .IsRequired()
                .HasMaxLength(50);

            // Stored as text ("Low", "Medium", "High") so the table is readable in SQL tools.
            entity.Property(workout => workout.IntensityLevel)
                .HasConversion<string>()
                .HasMaxLength(10);
        });
    }
}
