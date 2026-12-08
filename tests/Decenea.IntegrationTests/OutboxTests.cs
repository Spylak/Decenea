using Decenea.Common.DataTransferObjects.Group;
using Decenea.Common.Enums;
using Decenea.Common.Requests.Group;
using Decenea.Domain.Aggregates.UserAggregate;
using Decenea.Infrastructure.Outbox;
using Decenea.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Decenea.IntegrationTests;

/// <summary>Tests for #19: domain events go through the transactional outbox to their handlers.</summary>
[Collection(ApiCollection.Name)]
public sealed class OutboxTests(DeceneaApiFactory factory)
{
    // DomainEvent is jsonb, so match its text in memory rather than with SQL LIKE.
    private async Task<List<OutboxMessage>> MessagesAsync(string typeName, string contains) =>
        (await factory.QueryAsync(db => db.Set<OutboxMessage>().AsNoTracking()
            .Where(m => m.Type.Contains(typeName))
            .ToListAsync()))
        .Where(m => m.DomainEvent.Contains(contains))
        .ToList();

    [Fact]
    public async Task Registration_is_delivered_to_handlers_after_commit()
    {
        var session = await ApiSession.CreateAsync(factory);

        var received = await Eventually.GetAsync(
            () => Task.FromResult(CapturingUserRegisteredHandler.Received.GetValueOrDefault(session.Email)),
            e => e is not null);
        received!.UserId.ShouldBe(session.UserId);

        var message = (await Eventually.GetAsync(() => MessagesAsync(nameof(UserRegistered), session.Email),
            m => m.Count == 1 && m[0].ProcessedOnUtc is not null)).Single();

        message.Error.ShouldBeNull();
        message.Attempts.ShouldBe(1);
        message.ToDomainEvent().ShouldBeOfType<UserRegistered>().UserId.ShouldBe(session.UserId);
    }

    [Fact]
    public async Task Adding_a_group_member_records_an_event()
    {
        var author = await ApiSession.CreateAsync(factory, UserRole.Member);
        var group = (await author.Groups.Create(new CreateGroupsRequest([new GroupDto { Name = "G" }]))).Data!.Single();
        var memberEmail = $"{Guid.NewGuid():N}@decenea.test";

        (await author.Groups.AddMembers(new AddGroupMembersRequest
        {
            GroupId = group.Id,
            GroupMembers = [new AddGroupMemberDto { GroupUserEmail = memberEmail, GroupRole = GroupRole.Member }]
        })).IsError.ShouldBeFalse();

        (await MessagesAsync("GroupMemberAdded", memberEmail)).ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Failing_messages_are_retried_then_parked()
    {
        var broken = new OutboxMessage
        {
            CreatedBy = "test",
            OccurredOnUtc = DateTime.UtcNow,
            Type = "Decenea.Domain.DoesNotExist, Decenea.Domain",
            DomainEvent = "{}"
        };
        await factory.QueryAsync(async db =>
        {
            db.ModifiedBy = "test";
            db.Set<OutboxMessage>().Add(broken);
            return await db.SaveChangesAsync(CancellationToken.None);
        });

        var parked = await Eventually.GetAsync(
            () => factory.QueryAsync(db => db.Set<OutboxMessage>().AsNoTracking().SingleAsync(m => m.Id == broken.Id)),
            m => m.ProcessedOnUtc is not null, TimeSpan.FromSeconds(30));

        parked.Attempts.ShouldBe(OutboxMessage.MaxAttempts);
        parked.Error.ShouldNotBeNullOrEmpty();
    }
}
