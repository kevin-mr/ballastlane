using Infrastructure.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

public sealed class LeaveDbContext(DbContextOptions<LeaveDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole, string>(options);
