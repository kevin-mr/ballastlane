namespace Application.Authentication;

public sealed class AuthService(IIdentityStore users, IAccessTokenIssuer tokens)
{
    private const int InitialLeaveDays = 20;

    public Task<RegistrationResult> RegisterAsync(
        string name, string email, string password, CancellationToken cancellationToken)
    {
        return users.CreateEmployeeAsync(name.Trim(), email.Trim(), password, InitialLeaveDays, cancellationToken);
    }

    public async Task<AccessToken?> LoginAsync(string email, string password)
    {
        var user = await users.VerifyCredentialsAsync(email.Trim(), password);
        return user is null ? null : tokens.Issue(user);
    }

    public Task<AuthUser?> GetUserAsync(string userId) => users.FindAsync(userId);
}
