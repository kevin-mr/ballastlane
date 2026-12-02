using Domain.Leave;
using Infrastructure.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

public sealed class LeaveDbContext(DbContextOptions<LeaveDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole, string>(options)
{
    public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        var request = builder.Entity<LeaveRequest>();
        request.HasIndex(item => new { item.EmployeeId, item.StartDate });
        request.Property(item => item.Reason).HasMaxLength(500);
        request.Property(item => item.Status).HasConversion<string>();
        request.Property(item => item.Version).HasDefaultValue(1).IsConcurrencyToken();
        request.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(item => item.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
        request.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(item => item.ReviewerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
