using Decenea.Common.Enums;
using Decenea.Common.Requests.Group;
using Decenea.Common.Requests.Test;
using Decenea.IntegrationTests.Infrastructure;

namespace Decenea.IntegrationTests;

/// <summary>Tests for #29: assignment windows and attempt limits.</summary>
[Collection(ApiCollection.Name)]
public sealed class AvailabilityTests(DeceneaApiFactory factory)
{
    private static async Task ConfigureAsync(TestScenario scenario, DateTime? opensAt = null, DateTime? closesAt = null, int maxAttempts = 1)
    {
        var configured = await scenario.Author.Groups.UpdateTestAssignment(new UpdateTestAssignmentRequest
        {
            GroupId = scenario.GroupId,
            TestId = scenario.Test.Id,
            OpensAt = opensAt,
            ClosesAt = closesAt,
            MaxAttempts = maxAttempts
        });
        configured.IsError.ShouldBeFalse(string.Join(", ", configured.Messages.Values));
    }

    private static async Task<Common.DataTransferObjects.Test.AssignedTestDto> ListingAsync(TestScenario scenario) =>
        (await scenario.Taker.Tests.GetAssigned()).Data!.Single(t => t.TestId == scenario.Test.Id);

    [Fact]
    public async Task Upcoming_tests_cannot_be_started()
    {
        var scenario = await TestScenario.CreateAsync(factory);
        await ConfigureAsync(scenario, opensAt: DateTime.UtcNow.AddHours(1));

        var active = await scenario.Taker.Tests.Get(new GetActiveTestRequest { Id = scenario.Test.Id });

        active.Messages.Keys.ShouldContain("Test.NotOpen");
        var listing = await ListingAsync(scenario);
        listing.Availability.ShouldBe(TestAvailability.Upcoming);
        listing.CanStart.ShouldBeFalse();
    }

    [Fact]
    public async Task Closed_tests_cannot_be_started()
    {
        var scenario = await TestScenario.CreateAsync(factory);
        await ConfigureAsync(scenario, opensAt: DateTime.UtcNow.AddHours(-2), closesAt: DateTime.UtcNow.AddHours(-1));

        var active = await scenario.Taker.Tests.Get(new GetActiveTestRequest { Id = scenario.Test.Id });

        active.Messages.Keys.ShouldContain("Test.Closed");
        (await ListingAsync(scenario)).Availability.ShouldBe(TestAvailability.Closed);
    }

    [Fact]
    public async Task Open_tests_can_be_started_and_then_continued()
    {
        var scenario = await TestScenario.CreateAsync(factory);
        await ConfigureAsync(scenario, closesAt: DateTime.UtcNow.AddDays(1));
        var before = await ListingAsync(scenario);
        before.Availability.ShouldBe(TestAvailability.Open);
        before.CanStart.ShouldBeTrue();

        (await scenario.Taker.Tests.Get(new GetActiveTestRequest { Id = scenario.Test.Id })).IsError.ShouldBeFalse();

        var after = await ListingAsync(scenario);
        after.CanContinue.ShouldBeTrue();
        after.LatestAttemptStatus.ShouldBe(AttemptStatus.InProgress);
    }

    [Fact]
    public async Task The_window_closing_ends_the_attempt()
    {
        var scenario = await TestScenario.CreateAsync(factory, minutesToComplete: 30);
        var closesAt = DateTime.UtcNow.AddMinutes(5);
        await ConfigureAsync(scenario, closesAt: closesAt);

        var active = (await scenario.Taker.Tests.Get(new GetActiveTestRequest { Id = scenario.Test.Id })).Data!;

        active.EndTime.ShouldNotBeNull().ShouldBe(closesAt, TimeSpan.FromSeconds(1));
        active.ClosesAt.ShouldNotBeNull().ShouldBe(closesAt, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task Takers_get_as_many_attempts_as_allowed()
    {
        var scenario = await TestScenario.CreateAsync(factory);
        await ConfigureAsync(scenario, maxAttempts: 2);
        var request = new StartAttemptRequest { TestId = scenario.Test.Id };

        var first = (await scenario.Taker.Tests.Get(new GetActiveTestRequest { Id = scenario.Test.Id })).Data!;
        first.AttemptNumber.ShouldBe(1);
        first.CanStartNewAttempt.ShouldBeFalse("the first attempt is still in progress");
        (await scenario.Taker.Tests.StartAttempt(request)).Messages.Keys.ShouldContain("Test.AttemptInProgress");

        await scenario.Taker.Tests.Submit(new SubmitTestRequest { TestId = scenario.Test.Id });
        var afterFirst = (await scenario.Taker.Tests.Get(new GetActiveTestRequest { Id = scenario.Test.Id })).Data!;
        afterFirst.CanStartNewAttempt.ShouldBeTrue();

        var second = await scenario.Taker.Tests.StartAttempt(request);
        second.IsError.ShouldBeFalse(string.Join(", ", second.Messages.Values));
        second.Data!.AttemptNumber.ShouldBe(2);
        second.Data.Status.ShouldBe(AttemptStatus.InProgress);
        second.Data.TestAnswers.ShouldBeEmpty();

        await scenario.Taker.Tests.Submit(new SubmitTestRequest { TestId = scenario.Test.Id });
        (await scenario.Taker.Tests.StartAttempt(request)).Messages.Keys.ShouldContain("Test.NoAttemptsLeft");

        var listing = await ListingAsync(scenario);
        listing.AttemptsUsed.ShouldBe(2);
        listing.CanStart.ShouldBeFalse();
    }

    [Fact]
    public async Task Invalid_settings_are_rejected()
    {
        var scenario = await TestScenario.CreateAsync(factory);

        var invalid = await scenario.Author.Groups.UpdateTestAssignment(new UpdateTestAssignmentRequest
        {
            GroupId = scenario.GroupId,
            TestId = scenario.Test.Id,
            OpensAt = DateTime.UtcNow.AddDays(2),
            ClosesAt = DateTime.UtcNow.AddDays(1),
            MaxAttempts = 0
        });

        invalid.Messages.Keys.ShouldBe(["Assignment.Window", "Assignment.MaxAttempts"], ignoreOrder: true);
    }

    [Fact]
    public async Task Only_group_owners_can_change_settings()
    {
        var scenario = await TestScenario.CreateAsync(factory);
        var stranger = await ApiSession.CreateAsync(factory, UserRole.Member);

        var changed = await stranger.Groups.UpdateTestAssignment(new UpdateTestAssignmentRequest
        {
            GroupId = scenario.GroupId,
            TestId = scenario.Test.Id,
            MaxAttempts = 5
        });

        changed.Messages.Keys.ShouldContain("Assignment.NotFound");
    }

    [Fact]
    public async Task Syncing_the_group_keeps_existing_settings()
    {
        var scenario = await TestScenario.CreateAsync(factory);
        await ConfigureAsync(scenario, maxAttempts: 3);

        (await scenario.Author.Groups.SyncTests(new SyncTestsRequest { GroupId = scenario.GroupId, TestIds = [scenario.Test.Id] }))
            .IsError.ShouldBeFalse();

        var group = (await scenario.Author.Groups.Get(new GetGroupRequest(scenario.GroupId))).Data!;
        group.TestAssignments.ShouldHaveSingleItem().MaxAttempts.ShouldBe(3);
    }
}
