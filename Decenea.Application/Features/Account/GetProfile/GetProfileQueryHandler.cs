using Decenea.Application.Abstractions.Persistance;
using Decenea.Application.Mappers;
using Decenea.Common.DataTransferObjects.User;
using Decenea.Domain.Aggregates.UserAggregate;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Decenea.Application.Features.Account.GetProfile;

public class GetProfileQueryHandler(IDeceneaDbContext dbContext) : ICommandHandler<GetProfileQuery, ErrorOr<UserDto>>
{
    public async Task<ErrorOr<UserDto>> ExecuteAsync(GetProfileQuery query, CancellationToken ct)
    {
        var user = await dbContext.Set<Domain.Aggregates.UserAggregate.User>().AsNoTracking().FirstOrDefaultAsync(u => u.Id == query.UserId, ct);
        return user is null ? Error.NotFound(description: "User not found.") : user.UserToUserDto();
    }
}
