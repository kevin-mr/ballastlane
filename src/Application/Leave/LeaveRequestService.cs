using Domain.Leave;

namespace Application.Leave;

public sealed class LeaveRequestService(ILeaveRequests requests, TimeProvider clock, TimeZoneInfo businessTimeZone)
{
    public async Task<LeaveWriteResult> CreateAsync(
        string employeeId, DateOnly startDate, DateOnly endDate, string reason, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        LeaveRequest request;
        try
        {
            request = LeaveRequest.Create(employeeId, startDate, endDate, reason, BusinessDate(now), now);
        }
        catch (ArgumentException error)
        {
            return new LeaveWriteResult(LeaveWriteStatus.Invalid, Error: error.Message);
        }

        var status = await requests.TryCreateAsync(request, cancellationToken);
        return new LeaveWriteResult(status, status == LeaveWriteStatus.Success ? request : null);
    }

    public Task<LeaveWriteResult> EditAsync(
        string employeeId, Guid requestId, int version, DateOnly startDate, DateOnly endDate, string reason,
        CancellationToken cancellationToken)
    {
        LeaveDetails details;
        try
        {
            details = LeaveDetails.Create(startDate, endDate, reason, BusinessDate(clock.GetUtcNow()));
        }
        catch (ArgumentException error)
        {
            return Task.FromResult(new LeaveWriteResult(LeaveWriteStatus.Invalid, Error: error.Message));
        }

        return requests.TryEditAsync(employeeId, requestId, version, details, cancellationToken);
    }

    public Task<LeaveWriteResult> WithdrawAsync(
        string employeeId, Guid requestId, int version, CancellationToken cancellationToken)
        => requests.TryWithdrawAsync(employeeId, requestId, version, cancellationToken);

    public Task<int?> GetBalanceAsync(string employeeId, CancellationToken cancellationToken)
        => requests.GetBalanceAsync(employeeId, cancellationToken);

    public Task<IReadOnlyList<LeaveRequest>> ListAsync(string employeeId, CancellationToken cancellationToken)
        => requests.ListAsync(employeeId, cancellationToken);

    public Task<LeaveRequest?> FindAsync(string employeeId, Guid requestId, CancellationToken cancellationToken)
        => requests.FindAsync(employeeId, requestId, cancellationToken);

    private DateOnly BusinessDate(DateTimeOffset now)
        => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, businessTimeZone).DateTime);
}
