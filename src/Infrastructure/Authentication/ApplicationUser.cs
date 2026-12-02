using Microsoft.AspNetCore.Identity;

namespace Infrastructure.Authentication;

public sealed class ApplicationUser : IdentityUser
{
    public required string Name { get; init; }

    public int? RemainingLeaveDays { get; set; }
}
