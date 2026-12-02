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
        CreateLeaveRequest request, CancellationToken cancellationToken)
    {
        var result = await requests.CreateAsync(
            EmployeeId, request.StartDate!.Value, request.EndDate!.Value, request.Reason, cancellationToken);

        switch (result.Status)
        {
            case CreateLeaveStatus.Created:
                var item = ToResponse(result.Request!);
                return CreatedAtAction(nameof(Detail), new { id = item.Id }, item);
            case CreateLeaveStatus.Invalid:
                return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid leave request",
                    detail: result.Error);
            case CreateLeaveStatus.EmployeeNotFound:
                return NotFound();
            case CreateLeaveStatus.Overlap:
                return ConflictProblem("The dates overlap a pending or approved request.");
            case CreateLeaveStatus.InsufficientBalance:
                return ConflictProblem("The request exceeds your remaining leave balance.");
            case CreateLeaveStatus.WriteContention:
                return ConflictProblem("Another change is in progress. Please submit the request again.");
            default:
                throw new InvalidOperationException("Unknown leave request outcome.");
        }
    }

    private ObjectResult ConflictProblem(string detail)
        => Problem(statusCode: StatusCodes.Status409Conflict, title: "Leave request conflict", detail: detail);

    private static LeaveRequestResponse ToResponse(LeaveRequest request)
        => new(request.Id, request.StartDate, request.EndDate, request.Reason, request.BusinessDays,
            request.Status.ToString(), request.CreatedAt);
}

public sealed record CreateLeaveRequest([Required] DateOnly? StartDate, [Required] DateOnly? EndDate,
    [Required] string Reason);

public sealed record LeaveBalanceResponse(int RemainingDays);

public sealed record LeaveRequestResponse(Guid Id, DateOnly StartDate, DateOnly EndDate, string Reason,
    int BusinessDays, string Status, DateTimeOffset CreatedAt);
