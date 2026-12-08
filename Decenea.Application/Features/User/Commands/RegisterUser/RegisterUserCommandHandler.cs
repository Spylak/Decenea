using Decenea.Application.Abstractions.Persistance;
using Decenea.Application.Helpers;
using Decenea.Application.Mappers;
using Decenea.Common.DataTransferObjects.User;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using Decenea.Application.Options;
using Microsoft.Extensions.Options;
using Serilog;

namespace Decenea.Application.Features.User.Commands.RegisterUser;

public class RegisterUserCommandHandler : ICommandHandler<RegisterUserCommand, ErrorOr<UserDto>>
{
    private readonly IDeceneaDbContext _dbContext;
    private readonly AuthOptions _authOptions;
    public RegisterUserCommandHandler(IDeceneaDbContext dbContext, IOptions<AuthOptions> authOptions)
    {
        _dbContext = dbContext;
        _authOptions = authOptions.Value;
    }
    public async Task<ErrorOr<UserDto>> ExecuteAsync(RegisterUserCommand command, CancellationToken cancellationToken)
    {
        try
        {
            var existingUser = await _dbContext
                .Set<Domain.Aggregates.UserAggregate.User>()
                .FirstOrDefaultAsync(i => i.Email == command.Email, cancellationToken);

            if (existingUser is not null)
            {
                return Error.NotFound(description: "Email already in use.");
            }
            
            var passwordHelper = new PasswordHelper(_authOptions.PepperBytes);
            var validatePassword = passwordHelper.ValidatePassword(command.Password);
        
            if (validatePassword.IsError)
                return validatePassword.Errors;
        
            var passHash = passwordHelper.HashPassword(command.Password);
            var user = Domain.Aggregates.UserAggregate.User.Create(command.FirstName,
                command.Email,
                command.UserName,
                command.LastName,
                command.MiddleName,
                command.PhoneNumber,
                passHash);

            if (user.IsError)
                return user.Errors;
            
            _dbContext.ModifiedBy = user.Value.Id;

            await _dbContext.Set<Domain.Aggregates.UserAggregate.User>()
                .AddAsync(user.Value, cancellationToken);
            
            var result = await _dbContext.SaveChangesAsync(cancellationToken);

            if (result.IsError)
                return result.Errors;
            
            var userDto = user.Value.UserToUserDto();
            return userDto;
        }
        catch (Exception ex)
        {
            Log.Error("Something went wrong registering user {email} : {ex}",command.Email,ex);
            return Error.Unexpected(description: ex.Message);
        }
    }
}