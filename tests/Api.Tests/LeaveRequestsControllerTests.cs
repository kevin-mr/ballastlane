using System.Security.Claims;
using Application.Leave;
using Domain.Leave;
using Leave.Api.Controllers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace Api.Tests;

public sealed class LeaveRequestsControllerTests
{
    [Fact]
    public async Task CreateReportsWriteContentionAsARetryableConflict()
    {
        var store = new BusyLeaveRequests();
        var clock = new FixedClock();
        var service = new LeaveRequestService(store, clock, TimeZoneInfo.Utc);
        var controller = new LeaveRequestsController(service, new LeaveReviewService(store, clock))
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "employee")], "Test"))
                }
            }
        };
        var request = new LeaveRequestInput(new DateOnly(2026, 1, 9), new DateOnly(2026, 1, 9), "Leave");

        var response = await controller.Create(request, CancellationToken.None);

        var conflict = Assert.IsType<ObjectResult>(response.Result);
        Assert.Equal(StatusCodes.Status409Conflict, conflict.StatusCode);
        var problem = Assert.IsType<ProblemDetails>(conflict.Value);
        Assert.Contains("submit the request again", problem.Detail);
    }

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 1, 9, 12, 0, 0, TimeSpan.Zero);
    }

    private sealed class BusyLeaveRequests : ILeaveRequests, ILeaveReviews
    {
        public Task<LeaveWriteStatus> TryCreateAsync(LeaveRequest request, CancellationToken cancellationToken)
            => Task.FromResult(LeaveWriteStatus.WriteContention);

        public Task<LeaveWriteResult> TryEditAsync(string employeeId, Guid requestId, int version, LeaveDetails details,
            CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<LeaveWriteResult> TryWithdrawAsync(string employeeId, Guid requestId, int version,
            CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<int?> GetBalanceAsync(string employeeId, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<IReadOnlyList<LeaveRequest>> ListAsync(string employeeId, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<LeaveRequest?> FindAsync(string employeeId, Guid requestId, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<IReadOnlyList<LeaveReview>> ListForReviewAsync(CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<LeaveReview?> FindForReviewAsync(Guid requestId, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<LeaveDecisionResult> TryDecideAsync(Guid requestId, int version, LeaveDecision decision,
            string reviewerId, DateTimeOffset reviewedAt, CancellationToken cancellationToken)
            => throw new NotSupportedException();
    }
}
