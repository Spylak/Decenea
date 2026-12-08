using System.Net;
using Decenea.Common.Apis;
using Decenea.Common.Common;
using Decenea.Common.DataTransferObjects.Auth;
using Decenea.Common.Requests.User;
using Decenea.WebApp.Abstractions;
using Decenea.WebApp.Middleware;

namespace Decenea.WebApp.Tests;

/// <summary>Regression tests for #47: a 401 is retried with refreshed tokens.</summary>
public sealed class TokenHandlerTests
{
    [Fact]
    public async Task Retries_with_the_new_access_token_after_a_successful_refresh()
    {
        var state = new FakeAuthState(access: "old-access", refresh: "refresh-1");
        var auth = new FakeAuthApi(new ApiResponseResult<AuthTokensResponse>(
            new AuthTokensResponse { AccessToken = "new-access", RefreshToken = "refresh-2" }, isError: false, messages: null));
        var inner = new SequenceHandler(HttpStatusCode.Unauthorized, HttpStatusCode.OK);

        var response = await Send(auth, state, inner);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        inner.AuthorizationHeaders.ShouldBe(["old-access", "new-access"]);
        auth.Requests.ShouldHaveSingleItem().ShouldBe(new RegenerateAuthTokensRequest("refresh-1", "old-access"));
        state.LoggedInWith!.AccessToken.ShouldBe("new-access");
        state.LoggedOut.ShouldBeFalse();
    }

    [Fact]
    public async Task Logs_out_when_the_refresh_is_rejected()
    {
        var state = new FakeAuthState(access: "old-access", refresh: "refresh-1");
        var auth = new FakeAuthApi(new ApiResponseResult<AuthTokensResponse>(null, isError: true, message: "Invalid refresh token."));
        var inner = new SequenceHandler(HttpStatusCode.Unauthorized);

        var response = await Send(auth, state, inner);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        inner.AuthorizationHeaders.Count.ShouldBe(1);
        state.LoggedOut.ShouldBeTrue();
    }

    private static Task<HttpResponseMessage> Send(IAuthApi auth, IAuthStateProvider state, HttpMessageHandler inner)
    {
        var client = new HttpClient(new TokenHandler(auth, state) { InnerHandler = inner });
        return client.GetAsync("http://api.test/api/tests/get-many", Xunit.TestContext.Current.CancellationToken);
    }

    private sealed class SequenceHandler(params HttpStatusCode[] statuses) : HttpMessageHandler
    {
        public List<string?> AuthorizationHeaders { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            AuthorizationHeaders.Add(request.Headers.Authorization?.Parameter);
            return Task.FromResult(new HttpResponseMessage(statuses[AuthorizationHeaders.Count - 1]));
        }
    }

    private sealed class FakeAuthApi(ApiResponseResult<AuthTokensResponse> refreshResult) : IAuthApi
    {
        public List<RegenerateAuthTokensRequest> Requests { get; } = [];
        public Task<ApiResponseResult<LoginUserResponse>> Login(LoginUserRequest request) => throw new NotSupportedException();
        public Task<ApiResponseResult<object>> Logout(LogoutRequest request) => throw new NotSupportedException();
        public Task<ApiResponseResult<object>> VerifyEmail(VerifyEmailRequest request) => throw new NotSupportedException();
        public Task<ApiResponseResult<object>> ResendVerification(EmailRequest request) => throw new NotSupportedException();
        public Task<ApiResponseResult<object>> ForgotPassword(EmailRequest request) => throw new NotSupportedException();
        public Task<ApiResponseResult<object>> ResetPassword(ResetPasswordRequest request) => throw new NotSupportedException();

        public Task<ApiResponseResult<AuthTokensResponse>> RefreshToken(RegenerateAuthTokensRequest request)
        {
            Requests.Add(request);
            return Task.FromResult(refreshResult);
        }
    }

    private sealed class FakeAuthState(string access, string refresh) : IAuthStateProvider
    {
        public AuthTokensResponse AuthTokensResponse { get; } = new() { AccessToken = access, RefreshToken = refresh };
        public AuthTokensResponse? LoggedInWith { get; private set; }
        public bool LoggedOut { get; private set; }
        public void NotifyAuthenticationStateChanged() { }

        public Task NotifyUserLogin(AuthTokensResponse loginUserResponse)
        {
            LoggedInWith = loginUserResponse;
            return Task.CompletedTask;
        }

        public Task NotifyUserLogout()
        {
            LoggedOut = true;
            return Task.CompletedTask;
        }
    }
}
