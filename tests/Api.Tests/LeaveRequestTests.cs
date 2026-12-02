using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Infrastructure;
using Infrastructure.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Api.Tests;

public sealed partial class LeaveRequestTests : IAsyncLifetime
{
    private const string Password = "Demo-only-Leave42!";
    private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("leave-requests-");
    private readonly string signingKey = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    private readonly FixedTimeProvider clock = new();
    private WebApplicationFactory<Auth.Api.Program> auth = null!;
    private WebApplicationFactory<Leave.Api.Program> leave = null!;
    private string DatabasePath => Path.Combine(directory.FullName, "leave.db");

    public async Task InitializeAsync()
    {
        auth = CreateHost<Auth.Api.Program>();
        leave = CreateHost<Leave.Api.Program>();
        await using var scope = auth.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<LeaveDbContext>().Database.MigrateAsync();
        await scope.ServiceProvider.GetRequiredService<ManagerSeeder>()
            .SeedAsync("manager@example.test", Password);
    }

    public async Task DisposeAsync()
    {
        await leave.DisposeAsync();
        await auth.DisposeAsync();

        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = DatabasePath,
            ForeignKeys = true
        }.ToString());
        SqliteConnection.ClearPool(connection);
        directory.Delete(recursive: true);
    }

    [Fact]
    public async Task EmployeeCanCreateAndReadTheirOwnPendingRequest()
    {
        using var employee = await CreateEmployeeClient("employee@example.test");
        using var other = await CreateEmployeeClient("other@example.test");
        using var created = await employee.PostAsJsonAsync("/api/leave-requests", new
        {
            startDate = "2026-01-09",
            endDate = "2026-01-12",
            reason = "  Family visit  ",
            employeeId = "foreign-id",
            status = "Approved",
            businessDays = 999
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.NotNull(created.Headers.Location);
        using var detail = await employee.GetAsync(created.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, detail.StatusCode);
        var request = await detail.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2, request.GetProperty("businessDays").GetInt32());
        Assert.Equal("Pending", request.GetProperty("status").GetString());
        Assert.Equal("Family visit", request.GetProperty("reason").GetString());

        using var foreign = await other.GetAsync(created.Headers.Location);
        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
        var employeeRequests = await employee.GetFromJsonAsync<JsonElement>("/api/leave-requests");
        var otherRequests = await other.GetFromJsonAsync<JsonElement>("/api/leave-requests");
        Assert.Single(employeeRequests.EnumerateArray());
        Assert.Empty(otherRequests.EnumerateArray());

        var balance = await employee.GetFromJsonAsync<JsonElement>("/api/leave-balance");
        Assert.Equal(20, balance.GetProperty("remainingDays").GetInt32());
    }

    [Fact]
    public async Task AnonymousAndManagerCannotUseEmployeeEndpoints()
    {
        using var anonymous = leave.CreateClient();
        using var manager = await Login("manager@example.test");
        using var noToken = await anonymous.GetAsync("/api/leave-balance");
        using var managerBalance = await manager.GetAsync("/api/leave-balance");
        using var managerCreate = await Submit(manager, "2026-01-09", "2026-01-12");
        Assert.Equal(HttpStatusCode.Unauthorized, noToken.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, managerBalance.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, managerCreate.StatusCode);
    }

    [Fact]
    public async Task OverlappingSubmissionsPersistExactlyOneRequest()
    {
        using var first = await CreateEmployeeClient("employee@example.test");
        using var second = await Login("employee@example.test");

        var responses = await Task.WhenAll(
            Task.Run(() => Submit(first, "2026-01-09", "2026-01-10")),
            Task.Run(() => Submit(second, "2026-01-10", "2026-01-12")));
        using var firstResponse = responses[0];
        using var secondResponse = responses[1];
        Assert.Contains(responses, response => response.StatusCode == HttpStatusCode.Created);
        Assert.Contains(responses, response => response.StatusCode == HttpStatusCode.Conflict);

        var list = await first.GetFromJsonAsync<JsonElement>("/api/leave-requests");
        Assert.Single(list.EnumerateArray());
    }

    [Theory]
    [InlineData("Pending", HttpStatusCode.Conflict)]
    [InlineData("Approved", HttpStatusCode.Conflict)]
    [InlineData("Rejected", HttpStatusCode.Created)]
    public async Task InclusiveOverlapDependsOnExistingStatus(string status, HttpStatusCode expected)
    {
        using var employee = await CreateEmployeeClient("employee@example.test");
        using var other = await CreateEmployeeClient("other@example.test");
        using var original = await Submit(employee, "2026-01-09", "2026-01-10");
        Assert.Equal(HttpStatusCode.Created, original.StatusCode);

        await using var scope = auth.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<LeaveDbContext>();
        await database.Database.ExecuteSqlInterpolatedAsync($"UPDATE LeaveRequests SET Status = {status}");

        // Both requests include Saturday, even though they count different weekdays.
        using var next = await Submit(employee, "2026-01-10", "2026-01-12");
        using var otherNext = await Submit(other, "2026-01-10", "2026-01-12");
        Assert.Equal(expected, next.StatusCode);
        Assert.Equal(HttpStatusCode.Created, otherNext.StatusCode);
    }

    [Fact]
    public async Task PendingRequestsDoNotReserveBalanceButEachRequestMustFit()
    {
        using var employee = await CreateEmployeeClient("employee@example.test");
        using var fifteenDays = await Submit(employee, "2026-01-05", "2026-01-23");
        using var tenDays = await Submit(employee, "2026-02-02", "2026-02-13");
        using var twentyOneDays = await Submit(employee, "2026-03-02", "2026-03-30");
        Assert.Equal(HttpStatusCode.Created, fifteenDays.StatusCode);
        Assert.Equal(HttpStatusCode.Created, tenDays.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, twentyOneDays.StatusCode);
        var problem = await twentyOneDays.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("balance", problem.GetProperty("detail").GetString());

        var list = await employee.GetFromJsonAsync<JsonElement>("/api/leave-requests");
        Assert.Equal(2, list.GetArrayLength());
        var balance = await employee.GetFromJsonAsync<JsonElement>("/api/leave-balance");
        Assert.Equal(20, balance.GetProperty("remainingDays").GetInt32());
    }

    [Fact]
    public async Task LaPazMidnightDeterminesTheDateAndYear()
    {
        using var employee = await CreateEmployeeClient("employee@example.test");
        clock.UtcNow = new DateTimeOffset(2026, 1, 1, 3, 59, 59, TimeSpan.Zero);
        using var previousYear = await Submit(employee, "2025-12-31", "2025-12-31");
        using var nextYear = await Submit(employee, "2026-01-01", "2026-01-01");
        Assert.Equal(HttpStatusCode.Created, previousYear.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, nextYear.StatusCode);

        clock.UtcNow = new DateTimeOffset(2026, 1, 1, 4, 0, 0, TimeSpan.Zero);
        using var today = await Submit(employee, "2026-01-01", "2026-01-01");
        using var yesterday = await Submit(employee, "2025-12-31", "2025-12-31");
        Assert.Equal(HttpStatusCode.Created, today.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, yesterday.StatusCode);
    }

    [Theory]
    [InlineData("2026-01-10", "2026-01-11", "Weekend only")]
    [InlineData("2026-01-09", "2026-01-09", "   ")]
    [InlineData("2026-01-09T00:00:00Z", "2026-01-09", "Timestamp")]
    [InlineData(null, "2026-01-09", "Missing start")]
    public async Task InvalidInputReturnsBadRequest(string? start, string end, string reason)
    {
        using var employee = await CreateEmployeeClient("employee@example.test");
        using var response = await Submit(employee, start, end, reason);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private async Task<HttpClient> CreateEmployeeClient(string email)
    {
        using var authClient = auth.CreateClient();
        using var response = await authClient.PostAsJsonAsync("/api/auth/register",
            new { name = "Demo Employee", email, password = Password });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await Login(email);
    }

    [Fact]
    public async Task OwnerCanEditAndWithdrawWithoutChangingBalance()
    {
        using var employee = await CreateEmployeeClient("employee@example.test");
        using var created = await Submit(employee, "2026-01-09", "2026-01-10");
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var url = created.Headers.Location!.AbsolutePath;

        using var updated = await Edit(employee, url, 1, "2026-01-09", "2026-01-12", "  Family visit  ");
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var request = await updated.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2, request.GetProperty("businessDays").GetInt32());
        Assert.Equal(2, request.GetProperty("version").GetInt32());
        Assert.Equal("Family visit", request.GetProperty("reason").GetString());
        Assert.Equal("Pending", request.GetProperty("status").GetString());

        using var deleted = await employee.DeleteAsync(url + "?version=2");
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        using var missing = await employee.GetAsync(url);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        var balance = await employee.GetFromJsonAsync<JsonElement>("/api/leave-balance");
        Assert.Equal(20, balance.GetProperty("remainingDays").GetInt32());
    }

    [Fact]
    public async Task StaleEditAndWithdrawPreserveTheNewerVersion()
    {
        using var employee = await CreateEmployeeClient("employee@example.test");
        using var created = await Submit(employee, "2026-01-09", "2026-01-09");
        var url = created.Headers.Location!.AbsolutePath;

        using var updated = await Edit(employee, url, 1, "2026-01-12", "2026-01-13", "Newer");
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        using var staleEdit = await Edit(employee, url, 1, "2026-01-09", "2026-01-09", "Stale");
        using var staleDelete = await employee.DeleteAsync(url + "?version=1");
        Assert.Equal(HttpStatusCode.Conflict, staleEdit.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, staleDelete.StatusCode);

        var request = await employee.GetFromJsonAsync<JsonElement>(url);
        Assert.Equal(2, request.GetProperty("version").GetInt32());
        Assert.Equal("Newer", request.GetProperty("reason").GetString());
    }

    [Fact]
    public async Task ForeignEmployeeCannotEditOrWithdraw()
    {
        using var owner = await CreateEmployeeClient("owner@example.test");
        using var other = await CreateEmployeeClient("other@example.test");
        using var created = await Submit(owner, "2026-01-09", "2026-01-09");
        var url = created.Headers.Location!.AbsolutePath;

        using var edit = await Edit(other, url, 1, "2026-01-09", "2026-01-09", "Different reason");
        using var delete = await other.DeleteAsync(url + "?version=1");
        Assert.Equal(HttpStatusCode.NotFound, edit.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
    }

    [Theory]
    [InlineData("Approved")]
    [InlineData("Rejected")]
    public async Task FinalizedRequestCannotBeEditedOrWithdrawn(string status)
    {
        using var employee = await CreateEmployeeClient("employee@example.test");
        using var created = await Submit(employee, "2026-01-09", "2026-01-09", "Original");
        var url = created.Headers.Location!.AbsolutePath;
        await using var scope = auth.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<LeaveDbContext>();
        await database.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE LeaveRequests SET Status = {status}, Version = Version + 1");

        using var edit = await Edit(employee, url, 2, "2026-01-09", "2026-01-12", "Changed");
        using var delete = await employee.DeleteAsync(url + "?version=2");
        Assert.Equal(HttpStatusCode.Conflict, edit.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, delete.StatusCode);
        var request = await employee.GetFromJsonAsync<JsonElement>(url);
        Assert.Equal(status, request.GetProperty("status").GetString());
        Assert.Equal("Original", request.GetProperty("reason").GetString());
        Assert.Equal(2, request.GetProperty("version").GetInt32());
    }

    [Fact]
    public async Task InvalidAndConflictingEditsPreserveTheRequest()
    {
        using var employee = await CreateEmployeeClient("employee@example.test");
        using var created = await Submit(employee, "2026-01-09", "2026-01-10", "Original");
        using var other = await Submit(employee, "2026-01-23", "2026-01-24");
        Assert.Equal(HttpStatusCode.Created, other.StatusCode);
        var url = created.Headers.Location!.AbsolutePath;

        var invalidInputs = new[]
        {
            (Start: "2026-01-01", End: "2026-01-02", Reason: "Past"),
            (Start: "2026-01-12", End: "2026-01-09", Reason: "Reversed"),
            (Start: "2026-01-10", End: "2026-01-11", Reason: "Weekend"),
            (Start: "2026-12-31", End: "2027-01-01", Reason: "Next year"),
            (Start: "2026-01-09", End: "2026-01-09", Reason: "   "),
            (Start: "2026-01-09", End: "2026-01-09", Reason: new string('x', 501))
        };
        foreach (var input in invalidInputs)
        {
            using var edit = await Edit(employee, url, 1, input.Start, input.End, input.Reason);
            Assert.Equal(HttpStatusCode.BadRequest, edit.StatusCode);
        }

        using var overlap = await Edit(employee, url, 1, "2026-01-24", "2026-01-26", "Weekend overlap");
        using var insufficient = await Edit(employee, url, 1, "2026-03-02", "2026-03-30", "Too long");
        Assert.Equal(HttpStatusCode.Conflict, overlap.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, insufficient.StatusCode);
        var request = await employee.GetFromJsonAsync<JsonElement>(url);
        Assert.Equal("Original", request.GetProperty("reason").GetString());
        Assert.Equal(1, request.GetProperty("version").GetInt32());
    }

    [Theory]
    [InlineData("")]
    [InlineData("?version=0")]
    [InlineData("?version=bad")]
    public async Task EditAndWithdrawRequireAValidVersion(string query)
    {
        using var employee = await CreateEmployeeClient("employee@example.test");
        using var created = await Submit(employee, "2026-01-09", "2026-01-09");
        var url = created.Headers.Location!.AbsolutePath + query;
        using var edit = await employee.PutAsJsonAsync(url,
            new { startDate = "2026-01-09", endDate = "2026-01-09", reason = "Edited" });
        using var delete = await employee.DeleteAsync(url);
        Assert.Equal(HttpStatusCode.BadRequest, edit.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, delete.StatusCode);
    }

    [Fact]
    public async Task WithdrawalAndCompetingStatusChangeHaveExactlyOneWinner()
    {
        using var employee = await CreateEmployeeClient("employee@example.test");
        using var created = await Submit(employee, "2026-01-09", "2026-01-09");
        var url = created.Headers.Location!.AbsolutePath;

        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var changeStatus = Task.Run(async () =>
        {
            await using var scope = auth.Services.CreateAsyncScope();
            var database = scope.ServiceProvider.GetRequiredService<LeaveDbContext>();
            await start.Task;
            return await database.Database.ExecuteSqlRawAsync("""
                UPDATE LeaveRequests SET Status = 'Approved', Version = Version + 1
                WHERE Status = 'Pending' AND Version = 1
                """);
        });
        var withdraw = Task.Run(async () =>
        {
            await start.Task;
            return await employee.DeleteAsync(url + "?version=1");
        });
        start.SetResult();
        await Task.WhenAll(changeStatus, withdraw);

        using var deletion = await withdraw;
        using var detail = await employee.GetAsync(url);
        if (await changeStatus == 1)
        {
            Assert.Equal(HttpStatusCode.Conflict, deletion.StatusCode);
            Assert.Equal(HttpStatusCode.OK, detail.StatusCode);
            var request = await detail.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("Approved", request.GetProperty("status").GetString());
            Assert.Equal(2, request.GetProperty("version").GetInt32());
        }
        else
        {
            Assert.Equal(0, await changeStatus);
            Assert.Equal(HttpStatusCode.NoContent, deletion.StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, detail.StatusCode);
        }
    }

    [Fact]
    public async Task OverlappingEditAndCreateCannotBothPersist()
    {
        using var employee = await CreateEmployeeClient("employee@example.test");
        using var otherSession = await Login("employee@example.test");
        using var original = await Submit(employee, "2026-01-09", "2026-01-09");
        var url = original.Headers.Location!.AbsolutePath;

        var responses = await Task.WhenAll(
            Task.Run(() => Edit(employee, url, 1, "2026-01-12", "2026-01-13", "Move dates")),
            Task.Run(() => Submit(otherSession, "2026-01-13", "2026-01-14")));
        using var edit = responses[0];
        using var create = responses[1];
        var list = await employee.GetFromJsonAsync<JsonElement>("/api/leave-requests");
        if (edit.StatusCode == HttpStatusCode.OK)
        {
            Assert.Equal(HttpStatusCode.Conflict, create.StatusCode);
            Assert.Single(list.EnumerateArray());
        }
        else
        {
            Assert.Equal(HttpStatusCode.Conflict, edit.StatusCode);
            Assert.Equal(HttpStatusCode.Created, create.StatusCode);
            Assert.Equal(2, list.GetArrayLength());
            Assert.Contains(list.EnumerateArray(), item => item.GetProperty("startDate").GetString() == "2026-01-09");
        }
    }

    private static Task<HttpResponseMessage> Edit(
        HttpClient client, string url, int version, string startDate, string endDate, string reason)
        => client.PutAsJsonAsync(url + "?version=" + version,
            new { startDate, endDate, reason, employeeId = "untrusted", status = "Approved", businessDays = 999 });

    private async Task<HttpClient> Login(string email)
    {
        using var authClient = auth.CreateClient();
        using var response = await authClient.PostAsJsonAsync("/api/auth/login", new { email, password = Password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var login = await response.Content.ReadFromJsonAsync<JsonElement>();
        var client = leave.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", login.GetProperty("accessToken").GetString());
        return client;
    }

    private static Task<HttpResponseMessage> Submit(HttpClient client, string? startDate, string endDate, string reason = "Leave")
        => client.PostAsJsonAsync("/api/leave-requests", new { startDate, endDate, reason });

    private WebApplicationFactory<TProgram> CreateHost<TProgram>() where TProgram : class
    {
        return new WebApplicationFactory<TProgram>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, configuration) =>
            {
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Database:Path"] = DatabasePath,
                    ["Jwt:Issuer"] = "Test.Auth",
                    ["Jwt:Audience"] = "Test.Api",
                    ["Jwt:SigningKey"] = signingKey,
                    ["Leave:BusinessTimeZone"] = "America/La_Paz"
                });
            });
            builder.ConfigureServices(services => services.AddSingleton<TimeProvider>(clock));
        });
    }

    private sealed class FixedTimeProvider : TimeProvider
    {
        public DateTimeOffset UtcNow { get; set; } = new(2026, 1, 3, 2, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => UtcNow;
    }
}
