using Decenea.Domain.Aggregates.TestAggregate;

namespace Decenea.UnitTests;

public sealed class TestUserTimingTests
{
    private static readonly DateTime Start = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Start_sets_the_deadline_from_the_time_limit()
    {
        var attempt = TestUser.Start("u", "t", Start, 45);

        attempt.StartTime.ShouldBe(Start);
        attempt.EndTime.ShouldBe(Start.AddMinutes(45));
        attempt.HasTimeLimit.ShouldBeTrue();
    }

    [Fact]
    public void A_zero_minute_limit_means_no_limit()
    {
        var attempt = TestUser.Start("u", "t", Start, 0);

        attempt.HasTimeLimit.ShouldBeFalse();
        attempt.AcceptsAnswersAt(Start.AddYears(1)).ShouldBeTrue();
        attempt.SecondsRemainingAt(Start).ShouldBeNull();
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(10 * 60, true)]
    [InlineData(10 * 60 + 30, true)]
    [InlineData(10 * 60 + 31, false)]
    public void Answers_are_accepted_until_the_deadline_plus_grace(int secondsAfterStart, bool accepted)
    {
        var attempt = TestUser.Start("u", "t", Start, 10);

        attempt.AcceptsAnswersAt(Start.AddSeconds(secondsAfterStart)).ShouldBe(accepted);
    }

    [Fact]
    public void Seconds_remaining_never_goes_negative()
    {
        var attempt = TestUser.Start("u", "t", Start, 1);

        attempt.SecondsRemainingAt(Start.AddSeconds(20)).ShouldBe(40);
        attempt.SecondsRemainingAt(Start.AddMinutes(5)).ShouldBe(0);
    }

    [Fact]
    public void Start_time_is_truncated_to_database_precision()
    {
        var precise = Start.AddTicks(7); // 700 ns, finer than PostgreSQL's microseconds

        var attempt = TestUser.Start("u", "t", precise, 10);

        attempt.StartTime.ShouldBe(Start);
        attempt.EndTime.ShouldBe(Start.AddMinutes(10));
    }
}
