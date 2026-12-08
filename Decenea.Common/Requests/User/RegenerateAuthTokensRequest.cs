namespace Decenea.Common.Requests.User;

/// <param name="RefreshToken">Identifies the session; it is rotated on every use.</param>
/// <param name="AccessToken">Not required; kept for older clients.</param>
public record RegenerateAuthTokensRequest(string RefreshToken, string? AccessToken = null);
