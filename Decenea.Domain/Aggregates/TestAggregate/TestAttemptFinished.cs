using Decenea.Common.Enums;
using Decenea.Domain.Common;

namespace Decenea.Domain.Aggregates.TestAggregate;

public sealed record TestAttemptFinished(string TestId, string UserId, string AttemptId, AttemptStatus Status) : DomainEvent;
