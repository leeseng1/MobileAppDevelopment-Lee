using FitnessTracker.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace FitnessTracker.Data
{
    public class FitnessTrackerDbContext(DbContextOptions<FitnessTrackerDbContext> options) : DbContext(options)
    {
        public DbSet<WorkoutEntry> WorkoutEntries => Set<WorkoutEntry>();

        public DbSet<FoodEntry> FoodEntries => Set<FoodEntry>();

        public DbSet<WorkoutGoalEntry> WorkoutGoals => Set<WorkoutGoalEntry>();

        public DbSet<DietGoalEntry> DietGoals => Set<DietGoalEntry>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Display helpers on WorkoutEntry are computed from stored fields, not stored themselves.
            modelBuilder.Entity<WorkoutEntry>(entity =>
            {
                entity.Ignore(workout => workout.HasPhoto);
                entity.Ignore(workout => workout.IsPending);
                entity.Ignore(workout => workout.IsSynced);
                entity.Ignore(workout => workout.IsRejected);
                entity.Ignore(workout => workout.SyncLabel);
            });

            modelBuilder.Entity<WorkoutGoalEntry>(entity =>
            {
                entity.Ignore(goal => goal.IsAchieved);
                entity.Ignore(goal => goal.Progress);
                entity.Ignore(goal => goal.ProgressPercent);
            });
        }
    }
}
