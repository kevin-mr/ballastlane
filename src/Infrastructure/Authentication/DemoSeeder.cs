using Application.Authentication;
using Domain.Leave;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Authentication;

public sealed class DemoSeeder(
    LeaveDbContext database, ManagerSeeder managerSeeder, UserManager<ApplicationUser> users, TimeProvider clock)
{
    private const string ManagerEmail = "manager@example.test";
    private const string AlexEmail = "alex.employee@example.test";
    private const string SamEmail = "sam.employee@example.test";
    private const string AlexId = "demo-employee-alex";
    private const string SamId = "demo-employee-sam";
    private const string DemoPassword = "LeaveDemo2026!";

    public async Task SeedAsync(TimeZoneInfo businessTimeZone,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        var alex = await users.FindByEmailAsync(AlexEmail);
        var sam = await users.FindByEmailAsync(SamEmail);

        // The two employee accounts are created with their fixtures in one transaction.
        // Their presence lets a rerun preserve all subsequent edits, decisions and withdrawals.
        if (alex is not null || sam is not null)
        {
            if (alex?.Id != AlexId || sam?.Id != SamId)
            {
                throw new InvalidOperationException("A demo employee email is already in use outside the demo seed.");
            }

            await managerSeeder.EnsureManagerAsync(ManagerEmail, DemoPassword);
            await transaction.CommitAsync(cancellationToken);
            return;
        }

        var manager = await managerSeeder.EnsureManagerAsync(ManagerEmail, DemoPassword);
        var now = clock.GetUtcNow();
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, businessTimeZone).DateTime);
        var (pendingDate, reviewedDate) = SelectDates(today);

        var approved = CreateRequest(AlexId, reviewedDate, "Family appointment", today, now);
        approved.Decide(LeaveDecision.Approve, manager.Id, now);
        var rejected = CreateRequest(SamId, reviewedDate, "Personal plans", today, now);
        rejected.Decide(LeaveDecision.Reject, manager.Id, now);

        await CreateEmployeeAsync(AlexId, AlexEmail, "Alex Rivera",
            AuthService.InitialLeaveDays - approved.BusinessDays);
        await CreateEmployeeAsync(SamId, SamEmail, "Sam Vega", AuthService.InitialLeaveDays);
        database.LeaveRequests.AddRange(
            approved, rejected,
            CreateRequest(AlexId, pendingDate, "Annual leave", today, now),
            CreateRequest(SamId, pendingDate, "Family visit", today, now));
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task CreateEmployeeAsync(string id, string email, string name, int balance)
    {
        var employee = new ApplicationUser
        {
            Id = id,
            Name = name,
            UserName = email,
            Email = email,
            RemainingLeaveDays = balance
        };
        EnsureSuccess(await users.CreateAsync(employee, DemoPassword));
        EnsureSuccess(await users.AddToRoleAsync(employee, UserRoles.Employee));
    }

    private static void EnsureSuccess(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            var errors = string.Join(" ", result.Errors.Select(error => error.Description));
            throw new InvalidOperationException($"Demo employee setup failed. {errors}");
        }
    }

    private static (DateOnly Pending, DateOnly Reviewed) SelectDates(DateOnly today)
    {
        var first = new DateOnly(today.Year, 1, 1);
        var last = new DateOnly(today.Year, 12, 31);
        var workdays = Enumerable.Range(first.DayNumber, last.DayNumber - first.DayNumber + 1)
            .Select(DateOnly.FromDayNumber)
            .Where(day => day.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday))
            .ToArray();

        var pending = workdays.FirstOrDefault(day => day >= today, workdays[^1]);
        var reviewed = workdays.LastOrDefault(day => day < pending, workdays[1]);
        return (pending, reviewed);
    }

    private static LeaveRequest CreateRequest(
        string employeeId, DateOnly date, string reason, DateOnly today, DateTimeOffset now)
    {
        var createdOn = date < today ? date : today;
        var createdAt = date < today
            ? new DateTimeOffset(date.ToDateTime(new TimeOnly(12, 0), DateTimeKind.Utc))
            : now;
        return LeaveRequest.Create(employeeId, date, date, reason, createdOn, createdAt);
    }
}
