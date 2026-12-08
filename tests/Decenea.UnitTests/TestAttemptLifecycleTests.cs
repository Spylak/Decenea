using Decenea.Common.Enums;
using Decenea.Domain.Aggregates.TestAggregate;

namespace Decenea.UnitTests;

public sealed class TestAttemptLifecycleTests
{
    private static readonly DateTime Start = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void A_started_attempt_is_in_progress()
    {
        var attempt = TestUser.Start("u", "t", Start, 10);

        attempt.Status.ShouldBe(AttemptStatus.InProgress);
        attempt.IsOpen.ShouldBeTrue();
    }

    [Fact]
    public void Submitting_locks_the_attempt_and_raises_an_event()
    {
        var attempt = TestUser.Start("u", "t", Start, 10);

        attempt.Submit(Start.AddMinutes(5)).IsError.ShouldBeFalse();

        attempt.Status.ShouldBe(AttemptStatus.Submitted);
        attempt.FinishedAt.ShouldBe(Start.AddMinutes(5));
        attempt.AcceptsAnswersAt(Start.AddMinutes(6)).ShouldBeFalse();
        attempt.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<TestAttemptFinished>().Status.ShouldBe(AttemptStatus.Submitted);
    }

    [Fact]
    public void Submitting_twice_is_rejected()
    {
        var attempt = TestUser.Start("u", "t", Start, 10);
        attempt.Submit(Start.AddMinutes(1));

        attempt.Submit(Start.AddMinutes(2)).FirstError.Code.ShouldBe("Test.AttemptClosed");
    }

    [Fact]
    public void Submitting_after_the_deadline_expires_the_attempt()
    {
        var attempt = TestUser.Start("u", "t", Start, 10);

        attempt.Submit(Start.AddMinutes(20)).FirstError.Code.ShouldBe("Test.TimeUp");

        attempt.Status.ShouldBe(AttemptStatus.Expired);
        attempt.FinishedAt.ShouldBe(attempt.EndTime);
    }

    [Fact]
    public void Expiry_only_applies_to_overdue_open_attempts()
    {
        var attempt = TestUser.Start("u", "t", Start, 10);

        attempt.ExpireIfOverdue(Start.AddMinutes(10).AddSeconds(30)).ShouldBeFalse("still within grace");
        attempt.ExpireIfOverdue(Start.AddMinutes(11)).ShouldBeTrue();
        attempt.ExpireIfOverdue(Start.AddMinutes(12)).ShouldBeFalse("already expired");
        attempt.DomainEvents.Count.ShouldBe(1);
    }

    [Fact]
    public void Untimed_attempts_never_expire()
    {
        var attempt = TestUser.Start("u", "t", Start, 0);

        attempt.ExpireIfOverdue(Start.AddYears(1)).ShouldBeFalse();
    }
}
