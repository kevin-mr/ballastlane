using Domain.Leave;

namespace Application.Leave;

public interface ILeaveRequests
{
    Task<int?> GetBalanceAsync(string employeeId, CancellationToken cancellationToken);
    Task<IReadOnlyList<LeaveRequest>> ListAsync(string employeeId, CancellationToken cancellationToken);
    Task<LeaveRequest?> FindAsync(string employeeId, Guid requestId, CancellationToken cancellationToken);
    Task<LeaveWriteStatus> TryCreateAsync(LeaveRequest request, CancellationToken cancellationToken);
    Task<LeaveWriteResult> TryEditAsync(string employeeId, Guid requestId, int version, LeaveDetails details,
        CancellationToken cancellationToken);
    Task<LeaveWriteResult> TryWithdrawAsync(string employeeId, Guid requestId, int version,
        CancellationToken cancellationToken);
}

public enum LeaveWriteStatus
{
    Success,
    Invalid,
    NotFound,
    Finalized,
    Stale,
    Overlap,
    InsufficientBalance,
    WriteContention
}

public sealed record LeaveWriteResult(LeaveWriteStatus Status, LeaveRequest? Request = null, string? Error = null);
