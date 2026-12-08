namespace Decenea.Common.DataTransferObjects.User;

/// <summary>The same for new and already registered addresses, so registration reveals nothing.</summary>
public class RegistrationResponse
{
    public const string CheckYourEmail = "Check your email to finish creating your account.";

    public string Message { get; set; } = CheckYourEmail;
}
