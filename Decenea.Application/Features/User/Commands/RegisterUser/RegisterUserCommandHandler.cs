using Decenea.Application.Abstractions.Persistance;
using Decenea.Application.Helpers;
using Decenea.Application.Mappers;
using Decenea.Common.DataTransferObjects.User;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using Decenea.Application.Options;
using Microsoft.Extensions.Options;

namespace Decenea.Application.Features.User.Commands.RegisterUser;

public class RegisterUserCommandHandler : ICommandHandler<RegisterUserCommand, ErrorOr<RegistrationResponse>>
{
    private readonly IDeceneaDbContext _dbContext;
    private readonly AuthOptions _authOptions;
    public RegisterUserCommandHandler(IDeceneaDbContext dbContext, IOptions<AuthOptions> authOptions)
    {
        _dbContext = dbContext;
        _authOptions = authOptions.Value;
    }
    /// <summary>
    /// Registers a new account, or emails the owner if the address is taken. Both paths return the same
    /// response and do the same password hashing, so neither the reply nor its timing shows which happened.
    /// </summary>
    public async Task<ErrorOr<RegistrationResponse>> ExecuteAsync(RegisterUserCommand command, CancellationToken cancellationToken)
    {
        var passwordHelper = new PasswordHelper(_authOptions.PepperBytes);
        var validatePassword = passwordHelper.ValidatePassword(command.Password);
        if (validatePassword.IsError)
            return validatePassword.Errors;

        var passHash = passwordHelper.HashPassword(command.Password);

        var existingUser = await _dbContext
            .Set<Domain.Aggregates.UserAggregate.User>()
            .FirstOrDefaultAsync(i => i.Email == command.Email, cancellationToken);

        if (existingUser is not null)
        {
            existingUser.NotifyRegistrationAttempt();
            _dbContext.ModifiedBy = existingUser.Id;
            await _dbContext.SaveChangesAsync(cancellationToken);
            return new RegistrationResponse();
        }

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
        await _dbContext.Set<Domain.Aggregates.UserAggregate.User>().AddAsync(user.Value, cancellationToken);

        var result = await _dbContext.SaveChangesAsync(cancellationToken);
        if (result.IsError)
            return result.Errors;

        return new RegistrationResponse();
    }
}