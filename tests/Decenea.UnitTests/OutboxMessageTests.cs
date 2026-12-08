using Decenea.Common.Enums;
using Decenea.Domain.Aggregates.GroupAggregate;
using Decenea.Domain.Aggregates.UserAggregate;
using Decenea.Infrastructure.Outbox;

namespace Decenea.UnitTests;

public sealed class OutboxMessageTests
{
    [Fact]
    public void Events_round_trip_with_their_runtime_type()
    {
        var original = new GroupMemberAdded("g1", "a@b.test", GroupRole.Member);

        var restored = OutboxMessage.From(original, "user").ToDomainEvent();

        restored.ShouldBeOfType<GroupMemberAdded>().ShouldBe(original);
    }

    [Fact]
    public void Registering_a_user_raises_an_event()
    {
        var user = User.Create("F", "u@x.test", "u", "L", "M", "0", "hash").Value;

        user.DomainEvents.ShouldHaveSingleItem().ShouldBe(new UserRegistered(user.Id, "u@x.test")
        {
            Id = user.DomainEvents.Single().Id,
            OccurredOnUtc = user.DomainEvents.Single().OccurredOnUtc
        });
    }

    [Fact]
    public void Failures_are_parked_after_the_maximum_attempts()
    {
        var message = OutboxMessage.From(new GroupMemberAdded("g", "e", GroupRole.Owner), "user");

        for (var i = 1; i < OutboxMessage.MaxAttempts; i++)
        {
            message.MarkFailed(DateTime.UtcNow, "boom");
            message.ProcessedOnUtc.ShouldBeNull();
        }

        message.MarkFailed(DateTime.UtcNow, "boom");
        message.ProcessedOnUtc.ShouldNotBeNull();
        message.Attempts.ShouldBe(OutboxMessage.MaxAttempts);
    }
}
