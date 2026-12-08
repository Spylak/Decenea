using Decenea.Common.Enums;
using Decenea.Domain.Common;

namespace Decenea.Domain.Aggregates.GroupAggregate;

public sealed record GroupMemberAdded(string GroupId, string Email, GroupRole Role) : DomainEvent;
