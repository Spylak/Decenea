using Decenea.Application.Features.Test.Attempts;
using Decenea.Common.Enums;
using Decenea.Domain.Aggregates.TestAggregate;

namespace Decenea.UnitTests;

public sealed class AttemptRulesTests
{
    private static readonly DateTime Now = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    private static TestGroup Assignment(DateTime? opens = null, DateTime? closes = null, int max = 1) =>
        new() { GroupId = Guid.NewGuid().ToString(), TestId = "t", OpensAt = opens, ClosesAt = closes, MaxAttempts = max };

    private static TestUser Finished(int number)
    {
        var attempt = TestUser.Start("u", "t", Now.AddHours(-1), 10, number);
        attempt.Submit(Now.AddHours(-1).AddMinutes(1));
        return attempt;
    }

    [Theory]
    [InlineData(-1, 1, TestAvailability.Open)]
    [InlineData(1, 2, TestAvailability.Upcoming)]
    [InlineData(-2, -1, TestAvailability.Closed)]
    public void Availability_follows_the_window(int opensInHours, int closesInHours, TestAvailability expected)
    {
        Assignment(Now.AddHours(opensInHours), Now.AddHours(closesInHours)).AvailabilityAt(Now).ShouldBe(expected);
    }

    [Fact]
    public void Configure_validates_the_window_and_attempts()
    {
        var assignment = Assignment();

        assignment.Configure(Now, Now.AddHours(-1), 0).Errors.Select(e => e.Code)
            .ShouldBe(["Assignment.Window", "Assignment.MaxAttempts"], ignoreOrder: true);
        assignment.Configure(Now, Now.AddHours(1), 3).IsError.ShouldBeFalse();
        assignment.MaxAttempts.ShouldBe(3);
    }

    [Fact]
    public void The_most_generous_open_assignment_applies()
    {
        var closed = Assignment(closes: Now.AddHours(-1), max: 10);
        var small = Assignment(max: 1);
        var generous = Assignment(max: 3);

        AttemptRules.Effective([closed, small, generous], Now).ShouldBe(generous);
    }

    [Fact]
    public void Starting_needs_an_open_window_and_attempts_left()
    {
        AttemptRules.CanStart(false, [Assignment(opens: Now.AddHours(1))], [], Now).FirstError.Code.ShouldBe("Test.NotOpen");
        AttemptRules.CanStart(false, [Assignment(closes: Now.AddHours(-1))], [], Now).FirstError.Code.ShouldBe("Test.Closed");
        AttemptRules.CanStart(false, [Assignment(max: 1)], [Finished(1)], Now).FirstError.Code.ShouldBe("Test.NoAttemptsLeft");
        AttemptRules.CanStart(false, [Assignment(max: 2)], [Finished(1)], Now).IsError.ShouldBeFalse();
        AttemptRules.CanStart(false, [], [], Now).IsError.ShouldBeTrue();
    }

    [Fact]
    public void Authors_can_always_preview_but_not_while_an_attempt_is_open()
    {
        AttemptRules.CanStart(true, [], [Finished(1), Finished(2)], Now).IsError.ShouldBeFalse();
        AttemptRules.CanStart(true, [], [TestUser.Start("u", "t", Now, 10)], Now).FirstError.Code.ShouldBe("Test.AttemptInProgress");
    }

    [Fact]
    public void An_attempt_ends_when_the_window_closes_if_that_is_sooner()
    {
        TestUser.Start("u", "t", Now, 60, closesAtUtc: Now.AddMinutes(10)).EndTime.ShouldBe(Now.AddMinutes(10));
        TestUser.Start("u", "t", Now, 5, closesAtUtc: Now.AddMinutes(10)).EndTime.ShouldBe(Now.AddMinutes(5));
        TestUser.Start("u", "t", Now, 0, closesAtUtc: Now.AddMinutes(10)).EndTime.ShouldBe(Now.AddMinutes(10));
    }
}
