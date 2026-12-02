namespace Domain.Leave;

public sealed class LeaveRequest
{
    private LeaveRequest()
    {
    }

    public Guid Id { get; private set; }
    public string EmployeeId { get; private set; } = string.Empty;
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public LeaveStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public string? ReviewerId { get; private set; }
    public DateTimeOffset? ReviewedAt { get; private set; }
    public int Version { get; private set; } = 1;
    public int BusinessDays => LeaveDetails.CountBusinessDays(StartDate, EndDate);

    public static LeaveRequest Create(
        string employeeId, DateOnly startDate, DateOnly endDate, string reason,
        DateOnly today, DateTimeOffset createdAt)
    {
        var details = LeaveDetails.Create(startDate, endDate, reason, today);
        return new LeaveRequest
        {
            Id = Guid.NewGuid(),
            EmployeeId = employeeId,
            StartDate = details.StartDate,
            EndDate = details.EndDate,
            Reason = details.Reason,
            Status = LeaveStatus.Pending,
            CreatedAt = createdAt
        };
    }

    public void Edit(LeaveDetails details)
    {
        if (Status != LeaveStatus.Pending)
        {
            throw new InvalidOperationException("Only a pending leave request can be edited.");
        }

        StartDate = details.StartDate;
        EndDate = details.EndDate;
        Reason = details.Reason;
        Version++;
    }

    public void Decide(LeaveDecision decision, string reviewerId, DateTimeOffset reviewedAt)
    {
        if (Status != LeaveStatus.Pending)
        {
            throw new InvalidOperationException("Only a pending leave request can be decided.");
        }

        Status = decision switch
        {
            LeaveDecision.Approve => LeaveStatus.Approved,
            LeaveDecision.Reject => LeaveStatus.Rejected,
            _ => throw new ArgumentOutOfRangeException(nameof(decision))
        };
        ReviewerId = reviewerId;
        ReviewedAt = reviewedAt;
        Version++;
    }
}
