using System.Data;
using Application.Leave;
using Domain.Leave;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Leave;

internal sealed class SqliteLeaveRequests(LeaveDbContext database) : ILeaveRequests, ILeaveReviews
{
    public Task<int?> GetBalanceAsync(string employeeId, CancellationToken cancellationToken)
        => database.Users.Where(user => user.Id == employeeId)
            .Select(user => user.RemainingLeaveDays)
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<LeaveRequest>> ListAsync(string employeeId, CancellationToken cancellationToken)
        => await database.LeaveRequests.AsNoTracking()
            .Where(request => request.EmployeeId == employeeId)
            .OrderByDescending(request => request.StartDate)
            .ThenBy(request => request.Id)
            .ToListAsync(cancellationToken);

    public Task<LeaveRequest?> FindAsync(string employeeId, Guid requestId, CancellationToken cancellationToken)
        => database.LeaveRequests.AsNoTracking()
            .SingleOrDefaultAsync(request => request.EmployeeId == employeeId && request.Id == requestId,
                cancellationToken);

    public async Task<IReadOnlyList<LeaveReview>> ListForReviewAsync(CancellationToken cancellationToken)
        => await (from request in database.LeaveRequests.AsNoTracking()
                  join employee in database.Users on request.EmployeeId equals employee.Id
                  orderby request.Status == LeaveStatus.Pending descending, request.StartDate descending, request.Id
                  select new LeaveReview(request, employee.Name, employee.Email!))
            .ToListAsync(cancellationToken);

    public Task<LeaveReview?> FindForReviewAsync(Guid requestId, CancellationToken cancellationToken)
        => (from request in database.LeaveRequests.AsNoTracking()
            join employee in database.Users on request.EmployeeId equals employee.Id
            where request.Id == requestId
            select new LeaveReview(request, employee.Name, employee.Email!))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<LeaveDecisionResult> TryDecideAsync(
        Guid requestId, int version, LeaveDecision decision, string reviewerId, DateTimeOffset reviewedAt,
        CancellationToken cancellationToken)
    {
        try
        {
            await using var transaction = await database.Database.BeginTransactionAsync(
                IsolationLevel.Serializable, cancellationToken);
            var request = await database.LeaveRequests.SingleOrDefaultAsync(item => item.Id == requestId, cancellationToken);
            if (request is null)
            {
                return new LeaveDecisionResult(LeaveWriteStatus.NotFound);
            }

            var pending = CheckPendingVersion(request, version);
            if (pending != LeaveWriteStatus.Success)
            {
                return new LeaveDecisionResult(pending);
            }

            if (decision == LeaveDecision.Approve)
            {
                var days = request.BusinessDays;
                // An Identity update using an older user snapshot must not restore the previous balance.
                var concurrencyStamp = Guid.NewGuid().ToString();
                var updated = await database.Users
                    .Where(user => user.Id == request.EmployeeId && user.RemainingLeaveDays >= days)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(
                        user => user.RemainingLeaveDays, user => user.RemainingLeaveDays - days)
                        .SetProperty(user => user.ConcurrencyStamp, concurrencyStamp),
                        cancellationToken);
                if (updated == 0)
                {
                    return new LeaveDecisionResult(LeaveWriteStatus.InsufficientBalance);
                }
            }

            request.Decide(decision, reviewerId, reviewedAt);
            await database.SaveChangesAsync(cancellationToken);
            var employee = await database.Users.Where(user => user.Id == request.EmployeeId)
                .Select(user => new { user.Name, user.Email })
                .SingleAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new LeaveDecisionResult(LeaveWriteStatus.Success,
                new LeaveReview(request, employee.Name, employee.Email!));
        }
        catch (DbUpdateConcurrencyException)
        {
            return new LeaveDecisionResult(LeaveWriteStatus.Stale);
        }
        catch (Exception error) when (IsWriteContention(error))
        {
            return new LeaveDecisionResult(LeaveWriteStatus.WriteContention);
        }
    }

    public async Task<LeaveWriteStatus> TryCreateAsync(LeaveRequest request, CancellationToken cancellationToken)
    {
        try
        {
            // SQLite takes the write lock before the eligibility queries.
            await using var transaction = await database.Database.BeginTransactionAsync(
                IsolationLevel.Serializable, cancellationToken);
            var eligibility = await CheckEligibilityAsync(request.EmployeeId, request.StartDate, request.EndDate,
                request.BusinessDays, excludedId: null, cancellationToken);
            if (eligibility != LeaveWriteStatus.Success)
            {
                return eligibility;
            }

            database.LeaveRequests.Add(request);
            await database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return LeaveWriteStatus.Success;
        }
        catch (Exception error) when (IsWriteContention(error))
        {
            return LeaveWriteStatus.WriteContention;
        }
    }

    public Task<LeaveWriteResult> TryEditAsync(
        string employeeId, Guid requestId, int version, LeaveDetails details, CancellationToken cancellationToken)
        => ChangePendingRequestAsync(employeeId, requestId, version, details, cancellationToken);

    public Task<LeaveWriteResult> TryWithdrawAsync(
        string employeeId, Guid requestId, int version, CancellationToken cancellationToken)
        => ChangePendingRequestAsync(employeeId, requestId, version, details: null, cancellationToken);

    private async Task<LeaveWriteResult> ChangePendingRequestAsync(
        string employeeId, Guid requestId, int version, LeaveDetails? details, CancellationToken cancellationToken)
    {
        try
        {
            await using var transaction = await database.Database.BeginTransactionAsync(
                IsolationLevel.Serializable, cancellationToken);
            var request = await database.LeaveRequests.SingleOrDefaultAsync(
                item => item.EmployeeId == employeeId && item.Id == requestId, cancellationToken);
            if (request is null)
            {
                return new LeaveWriteResult(LeaveWriteStatus.NotFound);
            }

            var pending = CheckPendingVersion(request, version);
            if (pending != LeaveWriteStatus.Success)
            {
                return new LeaveWriteResult(pending);
            }

            if (details is null)
            {
                database.LeaveRequests.Remove(request);
            }
            else
            {
                var eligibility = await CheckEligibilityAsync(employeeId, details.StartDate, details.EndDate,
                    details.BusinessDays, requestId, cancellationToken);
                if (eligibility != LeaveWriteStatus.Success)
                {
                    return new LeaveWriteResult(eligibility);
                }

                request.Edit(details);
            }

            await database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new LeaveWriteResult(LeaveWriteStatus.Success, details is null ? null : request);
        }
        catch (DbUpdateConcurrencyException)
        {
            return new LeaveWriteResult(LeaveWriteStatus.Stale);
        }
        catch (Exception error) when (IsWriteContention(error))
        {
            return new LeaveWriteResult(LeaveWriteStatus.WriteContention);
        }
    }

    private static LeaveWriteStatus CheckPendingVersion(LeaveRequest request, int version)
    {
        if (request.Status != LeaveStatus.Pending)
        {
            return LeaveWriteStatus.Finalized;
        }

        return request.Version == version ? LeaveWriteStatus.Success : LeaveWriteStatus.Stale;
    }

    private async Task<LeaveWriteStatus> CheckEligibilityAsync(
        string employeeId, DateOnly startDate, DateOnly endDate, int days, Guid? excludedId,
        CancellationToken cancellationToken)
    {
        var balance = await GetBalanceAsync(employeeId, cancellationToken);
        if (balance is null)
        {
            return LeaveWriteStatus.NotFound;
        }

        if (days > balance.Value)
        {
            return LeaveWriteStatus.InsufficientBalance;
        }

        var overlaps = await database.LeaveRequests.AnyAsync(existing =>
            existing.EmployeeId == employeeId && existing.Id != excludedId
            && (existing.Status == LeaveStatus.Pending || existing.Status == LeaveStatus.Approved)
            && existing.StartDate <= endDate && existing.EndDate >= startDate,
            cancellationToken);
        return overlaps ? LeaveWriteStatus.Overlap : LeaveWriteStatus.Success;
    }

    private static bool IsWriteContention(Exception error)
    {
        var sqliteError = error is DbUpdateException ? error.InnerException as SqliteException : error as SqliteException;
        return sqliteError?.SqliteErrorCode is 5 or 6; // SQLITE_BUSY or SQLITE_LOCKED
    }
}
