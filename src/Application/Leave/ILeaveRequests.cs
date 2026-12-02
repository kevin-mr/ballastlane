using Domain.Leave;

namespace Application.Leave;

public interface ILeaveRequests
{
    Task<int?> GetBalanceAsync(string employeeId, CancellationToken cancellationToken);
    Task<IReadOnlyList<LeaveRequest>> ListAsync(string employeeId, CancellationToken cancellationToken);
    Task<LeaveRequest?> FindAsync(string employeeId, Guid requestId, CancellationToken cancellationToken);
    Task<CreateLeaveStatus> TryCreateAsync(LeaveRequest request, CancellationToken cancellationToken);
}

public enum CreateLeaveStatus
{
    Created,
    Invalid,
    EmployeeNotFound,
    Overlap,
    InsufficientBalance,
    WriteContention
}
