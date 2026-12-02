using System.ComponentModel.DataAnnotations;
using Application.Authentication;
using Application.Leave;
using Domain.Leave;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Leave.Api.Controllers;

[ApiController]
[Authorize(Roles = UserRoles.Employee)]
[Route("api/leave-requests")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class LeaveRequestsController(LeaveRequestService requests) : ControllerBase
{
    private string EmployeeId => User.Identity!.Name!;

    [HttpGet("/api/leave-balance")]
    public async Task<ActionResult<LeaveBalanceResponse>> Balance(CancellationToken cancellationToken)
    {
        var balance = await requests.GetBalanceAsync(EmployeeId, cancellationToken);
        return balance is null ? NotFound() : Ok(new LeaveBalanceResponse(balance.Value));
    }

    [HttpGet]
    public async Task<ActionResult<LeaveRequestResponse[]>> List(CancellationToken cancellationToken)
    {
        var items = await requests.ListAsync(EmployeeId, cancellationToken);
        return Ok(items.Select(ToResponse).ToArray());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<LeaveRequestResponse>> Detail(Guid id, CancellationToken cancellationToken)
    {
        var item = await requests.FindAsync(EmployeeId, id, cancellationToken);
        return item is null ? NotFound() : Ok(ToResponse(item));
    }

    [HttpPost]
    public async Task<ActionResult<LeaveRequestResponse>> Create(
        LeaveRequestInput request, CancellationToken cancellationToken)
    {
        var result = await requests.CreateAsync(
            EmployeeId, request.StartDate!.Value, request.EndDate!.Value, request.Reason, cancellationToken);

        if (result.Status != LeaveWriteStatus.Success)
        {
            return Failure(result);
        }

        var item = ToResponse(result.Request!);
        return CreatedAtAction(nameof(Detail), new { id = item.Id }, item);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<LeaveRequestResponse>> Edit(
        Guid id, [FromQuery, Required, Range(1, int.MaxValue)] int? version,
        LeaveRequestInput request, CancellationToken cancellationToken)
    {
        var result = await requests.EditAsync(EmployeeId, id, version!.Value,
            request.StartDate!.Value, request.EndDate!.Value, request.Reason, cancellationToken);

        return result.Status == LeaveWriteStatus.Success ? Ok(ToResponse(result.Request!)) : Failure(result);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Withdraw(
        Guid id, [FromQuery, Required, Range(1, int.MaxValue)] int? version, CancellationToken cancellationToken)
    {
        var result = await requests.WithdrawAsync(EmployeeId, id, version!.Value, cancellationToken);
        return result.Status == LeaveWriteStatus.Success ? NoContent() : Failure(result);
    }

    private ActionResult Failure(LeaveWriteResult result) => result.Status switch
    {
        LeaveWriteStatus.Invalid => Problem(statusCode: StatusCodes.Status400BadRequest,
            title: "Invalid leave request", detail: result.Error),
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
            request.Status.ToString(), request.CreatedAt, request.Version);
}

public sealed record LeaveRequestInput([Required] DateOnly? StartDate, [Required] DateOnly? EndDate,
    [Required] string Reason);

public sealed record LeaveBalanceResponse(int RemainingDays);

public sealed record LeaveRequestResponse(Guid Id, DateOnly StartDate, DateOnly EndDate, string Reason,
    int BusinessDays, string Status, DateTimeOffset CreatedAt, int Version);
