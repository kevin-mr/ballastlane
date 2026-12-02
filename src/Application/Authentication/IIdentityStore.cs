namespace Application.Authentication;

public interface IIdentityStore
{
    Task<RegistrationResult> CreateEmployeeAsync(
        string name, string email, string password, int initialLeaveDays, CancellationToken cancellationToken);

    Task<AuthUser?> VerifyCredentialsAsync(string email, string password);

    Task<AuthUser?> FindAsync(string userId);
}

public sealed record AuthUser(string Id, string Name, string Email, string Role);

public sealed record RegistrationResult(RegistrationStatus Status, AuthUser? User = null, string[]? Errors = null);

public enum RegistrationStatus
{
    Created,
    DuplicateEmail,
    Invalid
}
