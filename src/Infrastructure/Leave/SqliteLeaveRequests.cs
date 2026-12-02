using System.Data;
using Application.Leave;
using Domain.Leave;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Leave;

internal sealed class SqliteLeaveRequests(LeaveDbContext database) : ILeaveRequests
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

    public async Task<CreateLeaveStatus> TryCreateAsync(LeaveRequest request, CancellationToken cancellationToken)
    {
        try
        {
            // The SQLite provider starts an immediate transaction before either eligibility query.
            await using var transaction = await database.Database.BeginTransactionAsync(
                IsolationLevel.Serializable, cancellationToken);
            var balance = await GetBalanceAsync(request.EmployeeId, cancellationToken);
            if (balance is null)
            {
                return CreateLeaveStatus.EmployeeNotFound;
            }

            if (request.BusinessDays > balance.Value)
            {
                return CreateLeaveStatus.InsufficientBalance;
            }

            var overlaps = await database.LeaveRequests.AnyAsync(existing =>
                existing.EmployeeId == request.EmployeeId
                && (existing.Status == LeaveStatus.Pending || existing.Status == LeaveStatus.Approved)
                && existing.StartDate <= request.EndDate && existing.EndDate >= request.StartDate,
                cancellationToken);
            if (overlaps)
            {
                return CreateLeaveStatus.Overlap;
            }

            database.LeaveRequests.Add(request);
            await database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return CreateLeaveStatus.Created;
        }
        catch (Exception error) when (IsWriteContention(error))
        {
            return CreateLeaveStatus.WriteContention;
        }
    }

    private static bool IsWriteContention(Exception error)
    {
        var sqliteError = error is DbUpdateException ? error.InnerException as SqliteException : error as SqliteException;
        return sqliteError?.SqliteErrorCode is 5 or 6; // SQLITE_BUSY or SQLITE_LOCKED
    }
}
