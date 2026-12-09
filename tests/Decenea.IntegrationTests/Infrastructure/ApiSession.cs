using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Decenea.Application.Abstractions.Persistance;
using Decenea.Common.Apis;
using Decenea.Common.Enums;
using Decenea.Common.Requests.User;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Refit;
using User = Decenea.Domain.Aggregates.UserAggregate.User;

namespace Decenea.IntegrationTests.Infrastructure;

/// <summary>
/// A registered, logged-in user talking to the API through the same Refit contracts the web app uses.
/// </summary>
public sealed class ApiSession
{
    public const string Password = "Passw0rd!Strong";

    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    public static readonly RefitSettings RefitSettings = new()
    {
        ContentSerializer = new SystemTextJsonContentSerializer(new JsonSerializerOptions
        {
            TypeInfoResolver = new DefaultJsonTypeInfoResolver(),
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true
        }),
        // Assert on the ApiResponseResult body for every status, like the web app does.
        ExceptionFactory = _ => ValueTask.FromResult<Exception?>(null)
    };

    private ApiSession(HttpClient http, string email)
    {
        Http = http;
        Email = email;
        Auth = RestService.ForGenerated<IAuthApi>(http, RefitSettings);
        Users = RestService.ForGenerated<IUserApi>(http, RefitSettings);
        Tests = RestService.ForGenerated<ITestApi>(http, RefitSettings);
        Groups = RestService.ForGenerated<IGroupApi>(http, RefitSettings);
        Questions = RestService.ForGenerated<IQuestionApi>(http, RefitSettings);
    }

    public HttpClient Http { get; }
    public string Email { get; }
    public string UserId { get; private set; } = string.Empty;
    public string? RefreshToken { get; private set; }
    public IAuthApi Auth { get; }
    public IUserApi Users { get; }
    public ITestApi Tests { get; }
    public IGroupApi Groups { get; }
    public IQuestionApi Questions { get; }

    public static HttpClient CreateClient(DeceneaApiFactory factory)
    {
        var http = factory.CreateClient();
        http.BaseAddress = new Uri(http.BaseAddress!, "api");
        return http;
    }

    public static async Task<ApiSession> CreateAsync(DeceneaApiFactory factory, UserRole role = UserRole.Guest, string? email = null)
    {
        var http = CreateClient(factory);
        email ??= $"{Guid.NewGuid():N}@decenea.test";

        var users = RestService.ForGenerated<IUserApi>(http, RefitSettings);
        var registered = await users.Register(new RegisterUserRequest
        {
            Email = email,
            UserName = email,
            FirstName = "Test",
            LastName = "User",
            MiddleName = "M",
            PhoneNumber = "0000000000",
            Password = Password
        });
        registered.IsError.ShouldBeFalse(string.Join(", ", registered.Messages.Values));

        if (role != UserRole.Guest)
            await SetRoleAsync(factory, email, role);

        var session = new ApiSession(http, email);
        await session.LoginAsync();
        session.UserId = (await session.Users.GetMe()).Data!.Id;
        return session;
    }

    public async Task LoginAsync(string password = Password)
    {
        var login = await Auth.Login(new LoginUserRequest { Email = Email, Password = password, RememberMe = true });
        login.IsError.ShouldBeFalse(string.Join(", ", login.Messages.Values));
        Http.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", login.Data!.AuthTokensResponse.AccessToken);
        RefreshToken = login.Data.AuthTokensResponse.RefreshToken;
    }

    public static async Task SetRoleAsync(DeceneaApiFactory factory, string email, UserRole role)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IDeceneaDbContext>();
        var user = await db.Set<User>().SingleAsync(u => u.Email == email);
        user.Role = role;
        db.ModifiedBy = user.Id;
        var saved = await db.SaveChangesAsync(CancellationToken.None);
        saved.IsError.ShouldBeFalse();
    }
}
