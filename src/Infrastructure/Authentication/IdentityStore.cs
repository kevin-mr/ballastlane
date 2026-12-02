using Application.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Authentication;

internal sealed class IdentityStore(LeaveDbContext database, UserManager<ApplicationUser> users) : IIdentityStore
{
    public async Task<RegistrationResult> CreateEmployeeAsync(
        string name, string email, string password, int initialLeaveDays, CancellationToken cancellationToken)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);

        if (await users.FindByEmailAsync(email) is not null)
        {
            return new RegistrationResult(RegistrationStatus.DuplicateEmail);
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            Name = name,
            RemainingLeaveDays = initialLeaveDays
        };

        var created = await users.CreateAsync(user, password);
        if (!created.Succeeded)
        {
            return new RegistrationResult(RegistrationStatus.Invalid,
                Errors: created.Errors.Select(error => error.Description).ToArray());
        }

        var assigned = await users.AddToRoleAsync(user, UserRoles.Employee);
        if (!assigned.Succeeded)
        {
            throw new InvalidOperationException("Unable to assign the Employee role.");
        }

        await transaction.CommitAsync(cancellationToken);
        return new RegistrationResult(RegistrationStatus.Created, ToAuthUser(user, UserRoles.Employee));
    }

    public async Task<AuthUser?> VerifyCredentialsAsync(string email, string password)
    {
        var user = await users.FindByEmailAsync(email);
        if (user is null || !await users.CheckPasswordAsync(user, password))
        {
            return null;
        }

        return await ReadProfileAsync(user);
    }

    public async Task<AuthUser?> FindAsync(string userId)
    {
        var user = await users.FindByIdAsync(userId);
        return user is null ? null : await ReadProfileAsync(user);
    }

    private async Task<AuthUser?> ReadProfileAsync(ApplicationUser user)
    {
        var roles = await users.GetRolesAsync(user);
        if (roles.Count == 1 && roles[0] is UserRoles.Employee or UserRoles.Manager)
        {
            return ToAuthUser(user, roles[0]);
        }

        return null;
    }

    private static AuthUser ToAuthUser(ApplicationUser user, string role)
        => new(user.Id, user.Name, user.Email!, role);
}
