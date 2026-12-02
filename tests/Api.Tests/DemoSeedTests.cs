using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Domain.Leave;
using Infrastructure;
using Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Api.Tests;

public sealed partial class LeaveRequestTests
{
    private const string AlexDemoEmail = "alex.employee@example.test";
    private const string SamDemoEmail = "sam.employee@example.test";

    [Fact]
    public async Task ReseedingPreservesEditedAndWithdrawnRequestsAndExistingPasswords()
    {
        await SeedDemo(Password);
        using var alex = await Login(AlexDemoEmail);
        using var sam = await Login(SamDemoEmail);
        using var manager = await Login("manager@example.test");
        var list = await manager.GetFromJsonAsync<JsonElement>("/api/leave-requests");
        Assert.Equal(4, list.GetArrayLength());
        Assert.Equal(19, await Balance(alex));
        Assert.Equal(20, await Balance(sam));

        var alexPending = await FindPending(alex);
        var alexPath = "/api/leave-requests/" + alexPending.GetProperty("id").GetString();
        using var edit = await Edit(alex, alexPath, 1, "2026-01-02", "2026-01-02", "Changed demo request");
        Assert.Equal(HttpStatusCode.OK, edit.StatusCode);
        using var decision = await Decide(manager, alexPath, "reject", version: 2);
        Assert.Equal(HttpStatusCode.OK, decision.StatusCode);

        var samPending = await FindPending(sam);
        using var withdrawal = await sam.DeleteAsync("/api/leave-requests/"
            + samPending.GetProperty("id").GetString() + "?version=1");
        Assert.Equal(HttpStatusCode.NoContent, withdrawal.StatusCode);

        await SeedDemo("Different-Demo42!");
        using var alexAfterReseed = await Login(AlexDemoEmail);
        using var samAfterReseed = await Login(SamDemoEmail);
        using var managerAfterReseed = await Login("manager@example.test");
        var requests = await managerAfterReseed.GetFromJsonAsync<JsonElement>("/api/leave-requests");
        Assert.Equal(3, requests.GetArrayLength());
        var saved = await alexAfterReseed.GetFromJsonAsync<JsonElement>(alexPath);
        Assert.Equal("Rejected", saved.GetProperty("status").GetString());
        Assert.Equal("Changed demo request", saved.GetProperty("reason").GetString());
        Assert.Equal(3, saved.GetProperty("version").GetInt32());
        Assert.Equal(19, await Balance(alexAfterReseed));
        Assert.Equal(20, await Balance(samAfterReseed));
    }

    [Theory]
    [InlineData(2026, 1, 1, 3, 2025)]
    [InlineData(2026, 1, 1, 4, 2026)]
    [InlineData(2023, 12, 31, 12, 2023)]
    public async Task DemoDatesStayInLaPazBusinessYear(
        int utcYear, int month, int day, int utcHour, int expectedYear)
    {
        clock.UtcNow = new DateTimeOffset(utcYear, month, day, utcHour, 0, 0, TimeSpan.Zero);
        await SeedDemo(Password);
        await using var scope = auth.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<LeaveDbContext>();
        var requests = await database.LeaveRequests.AsNoTracking().ToListAsync();
        Assert.Equal(4, requests.Count);

        Assert.All(requests, request =>
        {
            Assert.Equal(expectedYear, request.StartDate.Year);
            Assert.Equal(1, request.BusinessDays);
            if (request.Status != LeaveStatus.Pending)
            {
                Assert.NotNull(request.ReviewerId);
                Assert.Equal(clock.UtcNow, request.ReviewedAt);
            }
        });
        Assert.All(requests.GroupBy(request => request.EmployeeId), employee =>
            Assert.Equal(2, employee.Select(request => request.StartDate).Distinct().Count()));
    }

    [Fact]
    public async Task DemoSetupDoesNotClaimAnExistingEmployeeEmail()
    {
        using var employee = await CreateEmployeeClient(AlexDemoEmail);
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => SeedDemo(Password));
        Assert.Contains("already in use", error.Message);

        using var manager = await Login("manager@example.test");
        var requests = await manager.GetFromJsonAsync<JsonElement>("/api/leave-requests");
        Assert.Empty(requests.EnumerateArray());
        Assert.Equal(20, await Balance(employee));
    }

    private async Task SeedDemo(string password)
    {
        await using var scope = auth.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<DemoSeeder>().SeedAsync(
            password, TimeZoneInfo.FindSystemTimeZoneById("America/La_Paz"));
    }

    private static async Task<JsonElement> FindPending(HttpClient client)
    {
        var requests = await client.GetFromJsonAsync<JsonElement>("/api/leave-requests");
        return Assert.Single(requests.EnumerateArray(), request => request.GetProperty("status").GetString() == "Pending");
    }
}
