using Domain.Leave;

namespace Application.Leave;

public sealed class LeaveRequestService(ILeaveRequests requests, TimeProvider clock, TimeZoneInfo businessTimeZone)
{
    public async Task<CreateLeaveResult> CreateAsync(
        string employeeId, DateOnly startDate, DateOnly endDate, string reason, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, businessTimeZone).DateTime);
        LeaveRequest request;
        try
        {
            request = LeaveRequest.Create(employeeId, startDate, endDate, reason, today, now);
        }
        catch (ArgumentException error)
        {
            return new CreateLeaveResult(CreateLeaveStatus.Invalid, Error: error.Message);
        }

        var status = await requests.TryCreateAsync(request, cancellationToken);
        return new CreateLeaveResult(status, status == CreateLeaveStatus.Created ? request : null);
    }

    public Task<int?> GetBalanceAsync(string employeeId, CancellationToken cancellationToken)
        => requests.GetBalanceAsync(employeeId, cancellationToken);

    public Task<IReadOnlyList<LeaveRequest>> ListAsync(string employeeId, CancellationToken cancellationToken)
        => requests.ListAsync(employeeId, cancellationToken);

    public Task<LeaveRequest?> FindAsync(string employeeId, Guid requestId, CancellationToken cancellationToken)
        => requests.FindAsync(employeeId, requestId, cancellationToken);
}

public sealed record CreateLeaveResult(CreateLeaveStatus Status, LeaveRequest? Request = null, string? Error = null);
