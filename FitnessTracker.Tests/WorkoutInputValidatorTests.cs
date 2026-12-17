using FitnessTracker.Services;
using Xunit;

namespace FitnessTracker.Tests;

public class WorkoutInputValidatorTests
{
    private static readonly DateTime Now = new(2026, 12, 16, 12, 0, 0);

    private static WorkoutInput Check(string? activity = "Running", string? duration = "30", string? calories = "250",
        bool hasReminder = false, DateTime? reminder = null) =>
        WorkoutInputValidator.Validate(activity, duration, calories, hasReminder, reminder ?? Now.AddDays(1), Now);

    [Fact]
    public void Valid_input_is_accepted_and_parsed()
    {
        var result = Check("  Running  ", "30", "250");

        Assert.True(result.IsValid);
        Assert.Equal("Running", result.Activity);
        Assert.Equal(30, result.Duration);
        Assert.Equal(250, result.Calories);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Blank_activity_is_refused(string? activity)
    {
        Assert.False(Check(activity: activity).IsValid);
    }

    [Fact]
    public void Activity_must_match_the_api_length_rules()
    {
        Assert.False(Check(activity: "R").IsValid);
        Assert.True(Check(activity: "Ru").IsValid);
        Assert.True(Check(activity: new string('a', 50)).IsValid);
        Assert.False(Check(activity: new string('a', 51)).IsValid);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-5")]
    [InlineData("1441")]
    [InlineData("abc")]
    [InlineData("")]
    [InlineData("12.5")]
    public void Duration_outside_the_api_range_is_refused(string duration)
    {
        Assert.False(Check(duration: duration).IsValid);
    }

    [Theory]
    [InlineData("1")]
    [InlineData("1440")]
    public void Duration_at_the_limits_is_accepted(string duration)
    {
        Assert.True(Check(duration: duration).IsValid);
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("20001")]
    [InlineData("many")]
    public void Calories_outside_the_api_range_are_refused(string calories)
    {
        Assert.False(Check(calories: calories).IsValid);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("20000")]
    public void Calories_at_the_limits_are_accepted(string calories)
    {
        Assert.True(Check(calories: calories).IsValid);
    }

    [Fact]
    public void Reminder_in_the_past_is_refused_only_when_a_reminder_is_set()
    {
        Assert.False(Check(hasReminder: true, reminder: Now.AddMinutes(-1)).IsValid);
        Assert.True(Check(hasReminder: false, reminder: Now.AddMinutes(-1)).IsValid);
        Assert.True(Check(hasReminder: true, reminder: Now.AddMinutes(1)).IsValid);
    }

    [Fact]
    public void An_invalid_result_carries_a_message_for_the_user()
    {
        var result = Check(duration: "0");

        Assert.False(result.IsValid);
        Assert.False(string.IsNullOrWhiteSpace(result.Error));
    }
}
