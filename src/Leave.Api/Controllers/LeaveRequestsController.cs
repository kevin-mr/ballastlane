using System.ComponentModel.DataAnnotations;
using Application.Authentication;
using Application.Leave;
using Domain.Leave;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Leave.Api.Controllers;

[ApiController]
[Route("api/leave-requests")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class LeaveRequestsController(LeaveRequestService requests, LeaveReviewService reviews) : ControllerBase
{
    private string UserId => User.Identity!.Name!;

    [Authorize(Roles = UserRoles.Employee)]
    [HttpGet("/api/leave-balance")]
    [ProducesResponseType<LeaveBalanceResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LeaveBalanceResponse>> Balance(CancellationToken cancellationToken)
    {
        var balance = await requests.GetBalanceAsync(UserId, cancellationToken);
        return balance is null ? NotFound() : Ok(new LeaveBalanceResponse(balance.Value));
    }

    [Authorize(Roles = UserRoles.Employee + "," + UserRoles.Manager)]
    [HttpGet]
    public async Task<ActionResult<LeaveRequestResponse[]>> List(CancellationToken cancellationToken)
    {
        if (User.IsInRole(UserRoles.Manager))
        {
            var reviewsForManager = await reviews.ListAsync(cancellationToken);
            return Ok(reviewsForManager.Select(ToManagerResponse).ToArray());
        }

        var items = await requests.ListAsync(UserId, cancellationToken);
        return Ok(items.Select(ToResponse).ToArray());
    }

    [Authorize(Roles = UserRoles.Employee + "," + UserRoles.Manager)]
    [HttpGet("{id:guid}")]
    [ProducesResponseType<LeaveRequestResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LeaveRequestResponse>> Detail(Guid id, CancellationToken cancellationToken)
    {
        if (User.IsInRole(UserRoles.Manager))
        {
            var review = await reviews.FindAsync(id, cancellationToken);
            return review is null ? NotFound() : Ok(ToManagerResponse(review));
        }

        var item = await requests.FindAsync(UserId, id, cancellationToken);
        return item is null ? NotFound() : Ok(ToResponse(item));
    }

    [Authorize(Roles = UserRoles.Employee)]
    [HttpPost]
    [ProducesResponseType<LeaveRequestResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<LeaveRequestResponse>> Create(
        LeaveRequestInput request, CancellationToken cancellationToken)
    {
        var result = await requests.CreateAsync(
            UserId, request.StartDate!.Value, request.EndDate!.Value, request.Reason, cancellationToken);

        if (result.Status != LeaveWriteStatus.Success)
        {
            return Failure(result.Status, result.Error);
        }

        var item = ToResponse(result.Request!);
        return CreatedAtAction(nameof(Detail), new { id = item.Id }, item);
    }

    [Authorize(Roles = UserRoles.Employee)]
    [HttpPut("{id:guid}")]
    [ProducesResponseType<LeaveRequestResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<LeaveRequestResponse>> Edit(
        Guid id, [FromQuery, Required, Range(1, int.MaxValue)] int? version,
        LeaveRequestInput request, CancellationToken cancellationToken)
    {
        var result = await requests.EditAsync(UserId, id, version!.Value,
            request.StartDate!.Value, request.EndDate!.Value, request.Reason, cancellationToken);

        return result.Status == LeaveWriteStatus.Success ? Ok(ToResponse(result.Request!)) : Failure(result.Status, result.Error);
    }

    [Authorize(Roles = UserRoles.Employee)]
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Withdraw(
        Guid id, [FromQuery, Required, Range(1, int.MaxValue)] int? version, CancellationToken cancellationToken)
    {
        var result = await requests.WithdrawAsync(UserId, id, version!.Value, cancellationToken);
        return result.Status == LeaveWriteStatus.Success ? NoContent() : Failure(result.Status);
    }

    [Authorize(Roles = UserRoles.Manager)]
    [HttpPost("{id:guid}/approve")]
    [ProducesResponseType<LeaveRequestResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<ActionResult<LeaveRequestResponse>> Approve(
        Guid id, [FromQuery, Required, Range(1, int.MaxValue)] int? version, CancellationToken cancellationToken)
        => Decide(id, version!.Value, LeaveDecision.Approve, cancellationToken);

    [Authorize(Roles = UserRoles.Manager)]
    [HttpPost("{id:guid}/reject")]
    [ProducesResponseType<LeaveRequestResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<ActionResult<LeaveRequestResponse>> Reject(
        Guid id, [FromQuery, Required, Range(1, int.MaxValue)] int? version, CancellationToken cancellationToken)
        => Decide(id, version!.Value, LeaveDecision.Reject, cancellationToken);

    private async Task<ActionResult<LeaveRequestResponse>> Decide(
        Guid id, int version, LeaveDecision decision, CancellationToken cancellationToken)
    {
        var result = await reviews.DecideAsync(id, version, decision, UserId, cancellationToken);
        return result.Status switch
        {
            LeaveWriteStatus.Success => Ok(ToManagerResponse(result.Review!)),
            LeaveWriteStatus.InsufficientBalance => ConflictProblem("The request exceeds the employee's remaining leave balance."),
            _ => Failure(result.Status)
        };
    }

    private ActionResult Failure(LeaveWriteStatus status, string? error = null) => status switch
    {
        LeaveWriteStatus.Invalid => Problem(statusCode: StatusCodes.Status400BadRequest,
            title: "Invalid leave request", detail: error),
        LeaveWriteStatus.NotFound => NotFound(),
        LeaveWriteStatus.Finalized => ConflictProblem("The request has been finalized. Reload it to see its status.",
            "urn:leave-request:changed"),
        LeaveWriteStatus.Stale => ConflictProblem("The request has changed. Reload it before trying again.",
            "urn:leave-request:changed"),
        LeaveWriteStatus.Overlap => ConflictProblem("The dates overlap a pending or approved request."),
        LeaveWriteStatus.InsufficientBalance => ConflictProblem("The request exceeds your remaining leave balance."),
        LeaveWriteStatus.WriteContention => ConflictProblem("Another change is in progress. Please submit the request again."),
        _ => throw new InvalidOperationException("Unknown leave request outcome.")
    };

    private ObjectResult ConflictProblem(string detail, string? type = null)
        => Problem(statusCode: StatusCodes.Status409Conflict, title: "Leave request conflict", detail: detail, type: type);

    private static LeaveRequestResponse ToResponse(LeaveRequest request)
        => new(request.Id, request.StartDate, request.EndDate, request.Reason, request.BusinessDays,
            request.Status.ToString(), request.CreatedAt, request.Version, request.ReviewedAt);

    private static LeaveRequestResponse ToManagerResponse(LeaveReview review)
        => ToResponse(review.Request) with
        {
            EmployeeName = review.EmployeeName,
            EmployeeEmail = review.EmployeeEmail,
            ReviewerId = review.Request.ReviewerId
        };
}

public sealed record LeaveRequestInput([Required] DateOnly? StartDate, [Required] DateOnly? EndDate,
    [Required] string Reason);

public sealed record LeaveBalanceResponse(int RemainingDays);

public sealed record LeaveRequestResponse(Guid Id, DateOnly StartDate, DateOnly EndDate, string Reason,
    int BusinessDays, string Status, DateTimeOffset CreatedAt, int Version, DateTimeOffset? ReviewedAt)
{
    public string? EmployeeName { get; init; }
    public string? EmployeeEmail { get; init; }
    public string? ReviewerId { get; init; }
}
