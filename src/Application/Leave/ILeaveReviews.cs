using Domain.Leave;

namespace Application.Leave;

public interface ILeaveReviews
{
    Task<IReadOnlyList<LeaveReview>> ListForReviewAsync(CancellationToken cancellationToken);
    Task<LeaveReview?> FindForReviewAsync(Guid requestId, CancellationToken cancellationToken);
    Task<LeaveDecisionResult> TryDecideAsync(Guid requestId, int version, LeaveDecision decision,
        string reviewerId, DateTimeOffset reviewedAt, CancellationToken cancellationToken);
}

public sealed record LeaveReview(LeaveRequest Request, string EmployeeName, string EmployeeEmail);

public sealed record LeaveDecisionResult(LeaveWriteStatus Status, LeaveReview? Review = null);
