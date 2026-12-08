using Decenea.Common.DataTransferObjects.Group;
using Decenea.Common.Enums;
using Decenea.Common.Requests.Group;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace Decenea.WebApp.Pages.Authorized;

public partial class GroupPage
{
    [Parameter] public string? GroupId { get; set; }
    [Inject] private ISnackbar Snackbar { get; set; } = null!;
    private string? TestIdToAdd { get; set; }
    private MudDialog MudDialog { get; set; }

    private GroupDto Group { get; set; } = new()
    {
        Name = "Initial"
    };

    private async Task AddTestToGroup()
    {
        var testIds = Group.TestDtos
            .Select(i => i.Id)
            .ToList();

        testIds.Add(TestIdToAdd);
        await GroupApi.SyncTests(new SyncTestsRequest
        {
            GroupId = Group.Id,
            TestIds = testIds
        });

        var result = await GroupApi.Get(new GetGroupRequest(GroupId));
        if (result is { IsError: false, Data: not null })
            Group = result.Data;
        StateHasChanged();
        await MudDialog.CloseAsync();
    }

    protected override async Task OnInitializedAsync()
    {
        if (GroupId is not null)
        {
            var result = await GroupApi.Get(new GetGroupRequest(GroupId));
            if (result is { IsError: false, Data: not null })
                Group = result.Data;
        }
    }

    private void AddGroupMember()
    {
        Group.GroupMembers.Add(new GroupMemberDto()
        {
            GroupId = Group.Id,
            GroupRole = GroupRole.Member,
            GroupUserEmail = "user@email.com"
        });
    }

    private async Task SaveChanges()
    {
        await GroupApi.AddMembers(new AddGroupMembersRequest()
        {
            GroupId = Group.Id,
            GroupMembers = Group.GroupMembers.Select(i => new AddGroupMemberDto()
            {
                GroupUserEmail = i.GroupUserEmail,
                GroupRole = i.GroupRole,
                Alias = i.Alias
            }).ToList()
        });
        if (GroupId is not null)
        {
            var result = await GroupApi.Get(new GetGroupRequest(GroupId));
            if (result is { IsError: false, Data: not null })
                Group = result.Data;
            StateHasChanged();
        }
    }

    private async Task RemoveGroupMember(string userEmail)
    {
        var groupMember = Group.GroupMembers.FirstOrDefault(i => i.GroupUserEmail == userEmail);
        if (groupMember is null)
        {
            return;
        }
        Group.GroupMembers.Remove(groupMember);
        await GroupApi.RemoveMembers(new RemoveGroupMembersRequest()
        {
            GroupId = Group.Id,
            GroupUserEmails = [groupMember.GroupUserEmail]
        });
    }

    private async Task RemoveTest(string testId)
    {
        var test = Group.TestDtos.FirstOrDefault(i => i.Id == testId);
        if (test is null)
        {
            return;
        }
        Group.TestDtos.Remove(test);
        await GroupApi.SyncTests(new SyncTestsRequest
        {
            GroupId = Group.Id,
            TestIds = Group.TestDtos.Select(i => i.Id).ToList()
        });
        var result = await GroupApi.Get(new GetGroupRequest(GroupId));
        if (result is { IsError: false, Data: not null })
            Group = result.Data;
        StateHasChanged();
    }

    private async Task UpdateGroupMember(GroupMemberDto groupMemberDto)
    {
        if (groupMemberDto.Version is null)
            return;

        await GroupApi.UpdateMember(new UpdateGroupMemberRequest
        {
            GroupId = Group.Id,
            UpdateGroupMemberDto = new UpdateGroupMemberDto
            {
                Version = groupMemberDto.Version,
                GroupUserEmail = groupMemberDto.GroupUserEmail,
                GroupRole = groupMemberDto.GroupRole,
                Alias = groupMemberDto.Alias
            }
        });
    }

    private sealed class AssignmentEdit
    {
        public required string TestId { get; init; }
        public DateTime? OpensAt { get; set; }
        public DateTime? ClosesAt { get; set; }
        public int MaxAttempts { get; set; } = 1;
    }

    private readonly Dictionary<string, AssignmentEdit> _assignmentEdits = new();

    // The API works in UTC; the form shows local time.
    private AssignmentEdit EditFor(TestAssignmentDto assignment)
    {
        if (!_assignmentEdits.TryGetValue(assignment.TestId, out var edit))
        {
            edit = new AssignmentEdit
            {
                TestId = assignment.TestId,
                OpensAt = assignment.OpensAt?.ToLocalTime(),
                ClosesAt = assignment.ClosesAt?.ToLocalTime(),
                MaxAttempts = assignment.MaxAttempts
            };
            _assignmentEdits[assignment.TestId] = edit;
        }

        return edit;
    }

    private async Task SaveAssignment(AssignmentEdit edit)
    {
        var result = await GroupApi.UpdateTestAssignment(new UpdateTestAssignmentRequest
        {
            GroupId = Group.Id,
            TestId = edit.TestId,
            OpensAt = edit.OpensAt is { } opens ? DateTime.SpecifyKind(opens, DateTimeKind.Local).ToUniversalTime() : null,
            ClosesAt = edit.ClosesAt is { } closes ? DateTime.SpecifyKind(closes, DateTimeKind.Local).ToUniversalTime() : null,
            MaxAttempts = edit.MaxAttempts
        });

        if (result.IsError)
            Snackbar.Add(string.Join(" ", result.Messages.Values), Severity.Error);
        else
            Snackbar.Add("Availability saved.", Severity.Success);
    }
}
