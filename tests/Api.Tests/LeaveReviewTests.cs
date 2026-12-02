using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Application.Leave;
using Domain.Leave;
using Infrastructure;
using Infrastructure.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Api.Tests;

public sealed partial class LeaveRequestTests
{
    [Fact]
    public async Task ManagerCanReviewRequestsAcrossEmployees()
    {
        using var first = await CreateEmployeeClient("first@example.test");
        using var second = await CreateEmployeeClient("second@example.test");
        using var manager = await Login("manager@example.test");
        using var firstRequest = await Submit(first, "2026-01-09", "2026-01-12");
        using var secondRequest = await Submit(second, "2026-01-09", "2026-01-12");

        var requests = await manager.GetFromJsonAsync<JsonElement>("/api/leave-requests");
        Assert.Equal(2, requests.GetArrayLength());
        Assert.Contains(requests.EnumerateArray(), item =>
            item.GetProperty("employeeEmail").GetString() == "first@example.test");
        Assert.Contains(requests.EnumerateArray(), item =>
            item.GetProperty("employeeEmail").GetString() == "second@example.test");

        var detail = await manager.GetFromJsonAsync<JsonElement>(PathOf(secondRequest));
        Assert.Equal("second@example.test", detail.GetProperty("employeeEmail").GetString());
        using var foreign = await first.GetAsync(PathOf(secondRequest));
        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
        Assert.Single((await first.GetFromJsonAsync<JsonElement>("/api/leave-requests")).EnumerateArray());
    }

    [Fact]
    public async Task ManagerApprovalRecordsReviewerAndDeductsBalance()
    {
        using var employee = await CreateEmployeeClient("employee@example.test");
        using var manager = await Login("manager@example.test");
        using var created = await Submit(employee, "2026-01-09", "2026-01-12");
        var path = PathOf(created);

        using var approved = await Decide(manager, path, "approve");
        Assert.Equal(HttpStatusCode.OK, approved.StatusCode);
        var body = await approved.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Approved", body.GetProperty("status").GetString());
        Assert.Equal(2, body.GetProperty("version").GetInt32());
        Assert.Equal(clock.UtcNow, body.GetProperty("reviewedAt").GetDateTimeOffset());
        await using var scope = auth.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<LeaveDbContext>();
        var reviewerId = await database.Users.Where(user => user.Email == "manager@example.test")
            .Select(user => user.Id).SingleAsync();
        Assert.Equal(reviewerId, body.GetProperty("reviewerId").GetString());
        Assert.Equal(18, await Balance(employee));
        var stored = await employee.GetFromJsonAsync<JsonElement>(path);
        Assert.Equal("Approved", stored.GetProperty("status").GetString());
    }

    [Fact]
    public async Task EmployeeCannotApproveOrRejectLeave()
    {
        using var employee = await CreateEmployeeClient("employee@example.test");
        using var created = await Submit(employee, "2026-01-09", "2026-01-12");
        var path = PathOf(created);
        using var approval = await Decide(employee, path, "approve");
        using var rejection = await Decide(employee, path, "reject");
        Assert.Equal(HttpStatusCode.Forbidden, approval.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, rejection.StatusCode);
    }

    [Fact]
    public async Task RejectionRecordsDecisionWithoutChangingBalance()
    {
        using var employee = await CreateEmployeeClient("employee@example.test");
        using var manager = await Login("manager@example.test");
        using var created = await Submit(employee, "2026-01-09", "2026-01-12");
        var path = PathOf(created);

        using var rejected = await Decide(manager, path, "reject");
        Assert.Equal(HttpStatusCode.OK, rejected.StatusCode);
        var body = await rejected.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Rejected", body.GetProperty("status").GetString());
        Assert.Equal(2, body.GetProperty("version").GetInt32());
        Assert.Equal(clock.UtcNow, body.GetProperty("reviewedAt").GetDateTimeOffset());
        Assert.False(string.IsNullOrWhiteSpace(body.GetProperty("reviewerId").GetString()));

        using var approveAfterRejection = await Decide(manager, path, "approve", version: 2);
        Assert.Equal(HttpStatusCode.Conflict, approveAfterRejection.StatusCode);
        Assert.Equal(20, await Balance(employee));
        var stored = await employee.GetFromJsonAsync<JsonElement>(path);
        Assert.Equal("Rejected", stored.GetProperty("status").GetString());
        Assert.Equal(2, stored.GetProperty("version").GetInt32());
    }

    [Fact]
    public async Task ADecisionUsingAnOldVersionDoesNotChangeTheEditedRequest()
    {
        using var employee = await CreateEmployeeClient("employee@example.test");
        using var manager = await Login("manager@example.test");
        using var created = await Submit(employee, "2026-01-09", "2026-01-12");
        var path = PathOf(created);
        using var updated = await Edit(employee, path, 1, "2026-01-09", "2026-01-12", "Edited reason");
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);

        using var stale = await Decide(manager, path, "approve");
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        var problem = await stale.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("urn:leave-request:changed", problem.GetProperty("type").GetString());
        var stored = await manager.GetFromJsonAsync<JsonElement>(path);
        Assert.Equal("Pending", stored.GetProperty("status").GetString());
        Assert.Equal(2, stored.GetProperty("version").GetInt32());
        Assert.Equal("Edited reason", stored.GetProperty("reason").GetString());
        Assert.Equal(20, await Balance(employee));
    }

    [Fact]
    public async Task ConcurrentApprovalOfTheSameRequestDeductsOnlyOnce()
    {
        using var employee = await CreateEmployeeClient("employee@example.test");
        using var first = await Login("manager@example.test");
        using var second = await Login("manager@example.test");
        using var created = await Submit(employee, "2026-01-09", "2026-01-12");
        var path = PathOf(created);
        var decisions = await Task.WhenAll(
            Task.Run(() => Decide(first, path, "approve")),
            Task.Run(() => Decide(second, path, "approve")));
        using var firstDecision = decisions[0];
        using var secondDecision = decisions[1];
        Assert.Single(decisions, response => response.StatusCode == HttpStatusCode.OK);
        Assert.Single(decisions, response => response.StatusCode == HttpStatusCode.Conflict);
        Assert.Equal(18, await Balance(employee));
        var stored = await first.GetFromJsonAsync<JsonElement>(path);
        Assert.Equal("Approved", stored.GetProperty("status").GetString());
        Assert.Equal(2, stored.GetProperty("version").GetInt32());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CompetingRequestsCannotOverspendTheBalance(bool concurrent)
    {
        using var employee = await CreateEmployeeClient("employee@example.test");
        using var first = await Login("manager@example.test");
        using var second = await Login("manager@example.test");
        using var fifteenDays = await Submit(employee, "2026-01-05", "2026-01-23");
        using var tenDays = await Submit(employee, "2026-02-02", "2026-02-13");
        var fifteenDayPath = PathOf(fifteenDays);
        var tenDayPath = PathOf(tenDays);
        var decisions = concurrent
            ? await Task.WhenAll(Task.Run(() => Decide(first, fifteenDayPath, "approve")),
                Task.Run(() => Decide(second, tenDayPath, "approve")))
            : new[] { await Decide(first, fifteenDayPath, "approve"), await Decide(second, tenDayPath, "approve") };
        using var fifteenDayDecision = decisions[0];
        using var tenDayDecision = decisions[1];
        Assert.Single(decisions, response => response.StatusCode == HttpStatusCode.OK);
        var conflict = Assert.Single(decisions, response => response.StatusCode == HttpStatusCode.Conflict);
        var problem = await conflict.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("remaining leave balance", problem.GetProperty("detail").GetString());
        var expectedBalance = fifteenDayDecision.IsSuccessStatusCode ? 5 : 10;
        Assert.Equal(expectedBalance, await Balance(employee));
        var list = await employee.GetFromJsonAsync<JsonElement>("/api/leave-requests");
        var approved = Assert.Single(list.EnumerateArray(), item => item.GetProperty("status").GetString() == "Approved");
        var pending = Assert.Single(list.EnumerateArray(), item => item.GetProperty("status").GetString() == "Pending");
        Assert.Equal(20 - expectedBalance, approved.GetProperty("businessDays").GetInt32());
        Assert.Equal(2, approved.GetProperty("version").GetInt32());
        Assert.Equal(1, pending.GetProperty("version").GetInt32());
        Assert.Equal(JsonValueKind.Null, pending.GetProperty("reviewedAt").ValueKind);
    }

    [Fact]
    public async Task ApprovalAndWithdrawalHaveOneWinnerAndTheMatchingBalance()
    {
        using var employee = await CreateEmployeeClient("employee@example.test");
        using var manager = await Login("manager@example.test");
        using var created = await Submit(employee, "2026-01-09", "2026-01-12");
        var path = PathOf(created);
        var responses = await Task.WhenAll(
            Task.Run(() => Decide(manager, path, "approve")),
            Task.Run(() => employee.DeleteAsync(path + "?version=1")));
        using var approval = responses[0];
        using var withdrawal = responses[1];
        using var detail = await employee.GetAsync(path);
        if (approval.StatusCode == HttpStatusCode.OK)
        {
            Assert.Equal(HttpStatusCode.Conflict, withdrawal.StatusCode);
            var stored = await detail.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("Approved", stored.GetProperty("status").GetString());
            Assert.Equal(18, await Balance(employee));
        }
        else
        {
            Assert.Equal(HttpStatusCode.NotFound, approval.StatusCode);
            Assert.Equal(HttpStatusCode.NoContent, withdrawal.StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, detail.StatusCode);
            Assert.Equal(20, await Balance(employee));
        }
    }

    [Fact]
    public async Task ApprovalRollsBackDeductionIfRecordingTheDecisionFails()
    {
        using var employee = await CreateEmployeeClient("employee@example.test");
        using var created = await Submit(employee, "2026-01-09", "2026-01-12");
        var path = PathOf(created);
        await using var scope = leave.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<LeaveDbContext>();
        var reviewerId = await database.Users.Where(user => user.Email == "manager@example.test")
            .Select(user => user.Id).SingleAsync();
        await database.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER FailAfterDeduction BEFORE UPDATE OF Status ON LeaveRequests
            WHEN NEW.Status = 'Approved'
              AND (SELECT RemainingLeaveDays FROM AspNetUsers WHERE Id = OLD.EmployeeId) = 18
            BEGIN
                SELECT RAISE(ABORT, 'forced failure after deduction');
            END
            """);

        var service = scope.ServiceProvider.GetRequiredService<LeaveReviewService>();
        var requestId = Guid.Parse(path.Split('/')[^1]);
        var failure = await Assert.ThrowsAsync<DbUpdateException>(() =>
            service.DecideAsync(requestId, 1, LeaveDecision.Approve, reviewerId, CancellationToken.None));
        Assert.Contains("forced failure after deduction", failure.InnerException!.Message);
        var stored = await employee.GetFromJsonAsync<JsonElement>(path);
        Assert.Equal("Pending", stored.GetProperty("status").GetString());
        Assert.Equal(1, stored.GetProperty("version").GetInt32());
        Assert.Equal(JsonValueKind.Null, stored.GetProperty("reviewedAt").ValueKind);
        Assert.Equal(20, await Balance(employee));
    }

    [Fact]
    public async Task StaleIdentityUpdateCannotRestoreTheDeductedBalance()
    {
        const string email = "employee@example.test";
        using var employee = await CreateEmployeeClient(email);
        using var manager = await Login("manager@example.test");
        using var created = await Submit(employee, "2026-01-09", "2026-01-12");
        await using var identityScope = auth.Services.CreateAsyncScope();
        var users = identityScope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var staleUser = await users.FindByEmailAsync(email);
        Assert.NotNull(staleUser);

        using var approved = await Decide(manager, PathOf(created), "approve");
        Assert.Equal(HttpStatusCode.OK, approved.StatusCode);
        var identityUpdate = await users.UpdateAsync(staleUser);

        Assert.False(identityUpdate.Succeeded);
        Assert.Contains(identityUpdate.Errors, error => error.Code == "ConcurrencyFailure");
        Assert.Equal(18, await Balance(employee));
    }

    private static string PathOf(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return response.Headers.Location!.AbsolutePath;
    }

    private static Task<HttpResponseMessage> Decide(HttpClient client, string path, string decision, int version = 1)
        => client.PostAsync(path + "/" + decision + "?version=" + version, content: null);

    private static async Task<int> Balance(HttpClient employee)
        => (await employee.GetFromJsonAsync<JsonElement>("/api/leave-balance")).GetProperty("remainingDays").GetInt32();
}
