using Application.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Authentication;

public sealed class ManagerSeeder(
    LeaveDbContext database, RoleManager<IdentityRole> roles, UserManager<ApplicationUser> users)
{
    public async Task SeedAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        await EnsureManagerAsync(email, password);
        await transaction.CommitAsync(cancellationToken);
    }

    internal async Task<ApplicationUser> EnsureManagerAsync(string email, string password)
    {
        foreach (var role in new[] { UserRoles.Employee, UserRoles.Manager })
        {
            if (!await roles.RoleExistsAsync(role))
            {
                EnsureSuccess(await roles.CreateAsync(new IdentityRole(role)));
            }
        }

        email = email.Trim();
        var manager = await users.FindByEmailAsync(email);
        if (manager is null)
        {
            manager = new ApplicationUser
            {
                UserName = email,
                Email = email,
                Name = "Demo Manager"
            };
            EnsureSuccess(await users.CreateAsync(manager, password));
            EnsureSuccess(await users.AddToRoleAsync(manager, UserRoles.Manager));
        }
        else
        {
            var existingRoles = await users.GetRolesAsync(manager);
            if (existingRoles.Count != 1 || existingRoles[0] != UserRoles.Manager)
            {
                throw new InvalidOperationException("The configured manager email already belongs to a non-manager account.");
            }
        }

        return manager;
    }

    private static void EnsureSuccess(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            var errors = string.Join(" ", result.Errors.Select(error => error.Description));
            throw new InvalidOperationException($"Manager setup failed. {errors}");
        }
    }
}
