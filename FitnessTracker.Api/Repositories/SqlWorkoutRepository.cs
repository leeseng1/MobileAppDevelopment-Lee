using FitnessTracker.Api.Database;
using FitnessTracker.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace FitnessTracker.Api.Repositories;

/// <summary>SQL Server (EF Core) implementation of the same interface the JSON repository implements.</summary>
public class SqlWorkoutRepository : IWorkoutRepository
{
    private readonly FitnessDbContext _db;

    public SqlWorkoutRepository(FitnessDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<Workout>> GetAllAsync(CancellationToken ct)
    {
        return await _db.Workouts.AsNoTracking().OrderBy(w => w.Id).ToListAsync(ct);
    }

    public async Task<Workout?> GetByIdAsync(int id, CancellationToken ct)
    {
        return await _db.Workouts.AsNoTracking().FirstOrDefaultAsync(w => w.Id == id, ct);
    }

    public async Task<Workout> AddAsync(Workout workout, CancellationToken ct)
    {
        workout.Id = 0; // the database assigns the id
        workout.CreatedAt = DateTime.UtcNow;

        _db.Workouts.Add(workout);
        await _db.SaveChangesAsync(ct);
        return workout;
    }

    public async Task<bool> UpdateAsync(Workout workout, CancellationToken ct)
    {
        var existing = await _db.Workouts.FirstOrDefaultAsync(w => w.Id == workout.Id, ct);
        if (existing is null)
        {
            return false;
        }

        existing.CurrentDate = workout.CurrentDate;
        existing.ActivityType = workout.ActivityType;
        existing.Duration = workout.Duration;
        existing.Sets = workout.Sets;
        existing.Reps = workout.Reps;
        existing.Weight = workout.Weight;
        existing.IntensityLevel = workout.IntensityLevel;
        existing.CaloriesBurned = workout.CaloriesBurned;

        await _db.SaveChangesAsync(ct);

        workout.CreatedAt = existing.CreatedAt; // client can't change this
        return true;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct)
    {
        var rows = await _db.Workouts.Where(w => w.Id == id).ExecuteDeleteAsync(ct);
        return rows > 0;
    }
}
