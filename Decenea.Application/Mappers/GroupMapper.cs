using Decenea.Common.DataTransferObjects.Group;
using Decenea.Domain.Aggregates.GroupAggregate;

namespace Decenea.Application.Mappers;

public static class GroupMapper
{
    public static GroupDto GroupToGroupDto(this Group group, bool includeMembers = false, bool includeTests = false)
    {
        return new GroupDto()
        {
            Id = group.Id,
            Name = group.Name,
            Version = group.Version,
            GroupMembers = group.GroupMembers
                .Select(i => i.GroupMemberToGroupMemberDto())
                .ToList(),
            TestDtos = group.TestGroups
                .Select(i => i.Test?.TestToTestDto())
                .Where(i => i != null)
                .ToList(),
            TestAssignments = group.TestGroups
                .Select(i => i.ToAssignmentDto())
                .ToList()
        };
    }

    public static TestAssignmentDto ToAssignmentDto(this Domain.Aggregates.TestAggregate.TestGroup assignment) => new()
    {
        TestId = assignment.TestId,
        Title = assignment.Test?.Title ?? string.Empty,
        OpensAt = assignment.OpensAt,
        ClosesAt = assignment.ClosesAt,
        MaxAttempts = assignment.MaxAttempts
    };

    public static GroupMemberDto GroupMemberToGroupMemberDto(this GroupMember groupMember)
    {
        return new GroupMemberDto()
        {
            GroupUserEmail = groupMember.GroupUserEmail,
            Alias = groupMember.Alias,
            Version = groupMember.Version,
            GroupId = groupMember.GroupId,
            GroupRole = groupMember.GroupRole
        };
    }
}