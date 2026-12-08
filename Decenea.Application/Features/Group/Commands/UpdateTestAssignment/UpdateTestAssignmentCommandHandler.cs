using Decenea.Application.Abstractions.Persistance;
using Decenea.Application.Mappers;
using Decenea.Common.DataTransferObjects.Group;
using Decenea.Common.Enums;
using Decenea.Domain.Aggregates.TestAggregate;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Decenea.Application.Features.Group.Commands.UpdateTestAssignment;

/// <summary>Sets when an assigned test is open and how many attempts members get. Group owners only.</summary>
public class UpdateTestAssignmentCommandHandler(IDeceneaDbContext dbContext)
    : ICommandHandler<UpdateTestAssignmentCommand, ErrorOr<TestAssignmentDto>>
{
    public async Task<ErrorOr<TestAssignmentDto>> ExecuteAsync(UpdateTestAssignmentCommand command, CancellationToken ct)
    {
        var assignment = await dbContext.Set<TestGroup>()
            .Include(tg => tg.Test)
            .FirstOrDefaultAsync(tg => tg.GroupId == command.GroupId && tg.TestId == command.TestId &&
                                       tg.Group!.GroupMembers.Any(m => m.GroupUserEmail == command.UserEmail &&
                                                                       m.GroupRole == GroupRole.Owner), ct);
        if (assignment is null)
            return Error.NotFound("Assignment.NotFound", "This test is not assigned to a group you own.");

        var configured = assignment.Configure(command.OpensAt?.ToUniversalTime(), command.ClosesAt?.ToUniversalTime(), command.MaxAttempts);
        if (configured.IsError)
            return configured.Errors;

        dbContext.ModifiedBy = command.UserId;
        var saved = await dbContext.SaveChangesAsync(ct);
        return saved.IsError ? saved.Errors : assignment.ToAssignmentDto();
    }
}
