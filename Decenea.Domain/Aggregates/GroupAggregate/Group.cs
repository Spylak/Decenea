using Decenea.Common.Enums;
using Decenea.Domain.Aggregates.TestAggregate;
using Decenea.Domain.Common;

namespace Decenea.Domain.Aggregates.GroupAggregate;

public class Group : AuditableAggregateRoot
{
    public Group(string? id)
    {
        Id = id ?? Ulid.NewUlid().ToString();
    }
    public required string Name { get; set; }
    private readonly List<GroupMember> _groupMembers = new();
    public IReadOnlyCollection<GroupMember> GroupMembers => _groupMembers.AsReadOnly();
    private List<TestGroup> _testGroups = new();
    public IReadOnlyCollection<TestGroup> TestGroups => _testGroups.AsReadOnly();
    public static Group Create(string name, string? id = null)
    {
        var group = new Group(id)
        {
            Name = name
        };

        return group;
    }

    /// <summary>Makes the group's assigned tests match <paramref name="testIds"/>, keeping existing assignments' settings.</summary>
    public void SyncTests(List<string> testIds)
    {
        var wanted = testIds.ToHashSet();
        _testGroups.RemoveAll(tg => !wanted.Contains(tg.TestId));
        foreach (var testId in wanted.Where(id => _testGroups.All(tg => tg.TestId != id)))
            _testGroups.Add(TestGroup.Create(Id, testId));
    }

    public void AddNewGroupMember(string userEmail, string groupId, GroupRole groupRole, string? alias = null)
    {
        _groupMembers.Add(new GroupMember()
        {
            GroupRole = groupRole,
            GroupUserEmail = userEmail,
            GroupId = groupId,
            Alias = alias
        });
        Raise(new GroupMemberAdded(groupId, userEmail, groupRole));
    }
}