using Domain.Leave;

namespace Application.Leave;

public sealed class LeaveReviewService(ILeaveReviews reviews, TimeProvider clock)
{
    public Task<IReadOnlyList<LeaveReview>> ListAsync(CancellationToken cancellationToken)
        => reviews.ListForReviewAsync(cancellationToken);

    public Task<LeaveReview?> FindAsync(Guid id, CancellationToken cancellationToken)
        => reviews.FindForReviewAsync(id, cancellationToken);

    public Task<LeaveDecisionResult> DecideAsync(Guid id, int version, LeaveDecision decision, string reviewerId,
        CancellationToken cancellationToken)
        => reviews.TryDecideAsync(id, version, decision, reviewerId, clock.GetUtcNow(), cancellationToken);
}
