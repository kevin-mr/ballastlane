using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Application.Authentication;
using Infrastructure;
using Infrastructure.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace Api.Tests;

public sealed class AuthenticationTests : IAsyncLifetime
{
    private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("leave-auth-");
    private readonly string signingKey = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    private const string Email = "employee@example.test";
    private const string Password = "Demo-only-Employee42!";
    private const string ManagerEmail = "manager@example.test";
    private const string ManagerPassword = "Demo-only-Manager42!";
    private const string Issuer = "Test.Auth";
    private const string Audience = "Test.Api";
    private WebApplicationFactory<Auth.Api.Program> auth = null!;
    private WebApplicationFactory<Leave.Api.Program> leave = null!;

    private string DatabasePath => Path.Combine(directory.FullName, "leave.db");

    public async Task InitializeAsync()
    {
        auth = CreateHost<Auth.Api.Program>();
        leave = CreateHost<Leave.Api.Program>();
        await using var scope = auth.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<LeaveDbContext>();
        await context.Database.MigrateAsync();
        var seeder = scope.ServiceProvider.GetRequiredService<ManagerSeeder>();
        await seeder.SeedAsync(ManagerEmail, ManagerPassword);
    }

    public async Task DisposeAsync()
    {
        try
        {
            await leave.DisposeAsync();
            await auth.DisposeAsync();
        }
        finally
        {
            using var connection = new SqliteConnection(ConnectionString());
            SqliteConnection.ClearPool(connection);
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task RegistrationUsesServerRoleAndAllowanceAndRejectsDuplicateEmail()
    {
        using var client = auth.CreateClient();
        using var created = await client.PostAsJsonAsync("/api/auth/register", new
        {
            name = "Demo Employee",
            email = Email,
            password = Password,
            role = "Manager",
            remainingLeaveDays = 999
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        using var duplicate = await client.PostAsJsonAsync("/api/auth/register",
            new { name = "Other Employee", email = Email.ToUpperInvariant(), password = Password });
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);

        await using var connection = new SqliteConnection(ConnectionString());
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT users.RemainingLeaveDays, users.PasswordHash, roles.Name
            FROM AspNetUsers AS users
            JOIN AspNetUserRoles AS memberships ON memberships.UserId = users.Id
            JOIN AspNetRoles AS roles ON roles.Id = memberships.RoleId
            WHERE users.Email = $email
            """;
        command.Parameters.AddWithValue("$email", Email);
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        Assert.Equal(20, reader.GetInt32(0));
        Assert.False(string.IsNullOrWhiteSpace(reader.GetString(1)));
        Assert.NotEqual(Password, reader.GetString(1));
        Assert.Equal("Employee", reader.GetString(2));
        Assert.False(await reader.ReadAsync());
    }

    [Fact]
    public async Task PublicAccessLoginAndRoleAuthorizationWorkAcrossBothHosts()
    {
        using var authClient = auth.CreateClient();
        using var leaveClient = leave.CreateClient();
        using var publicInfo = await authClient.GetAsync("/api/auth/public");
        Assert.Equal(HttpStatusCode.OK, publicInfo.StatusCode);
        using var anonymous = await authClient.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        using var missing = await leaveClient.GetAsync("/test/authentication/manager");
        Assert.Equal(HttpStatusCode.Unauthorized, missing.StatusCode);
        using var defaultPolicy = await leaveClient.GetAsync("/test/authentication/signed-in");
        Assert.Equal(HttpStatusCode.Unauthorized, defaultPolicy.StatusCode);

        using var registered = await authClient.PostAsJsonAsync("/api/auth/register",
            new { name = "Demo Employee", email = Email, password = Password });
        Assert.Equal(HttpStatusCode.Created, registered.StatusCode);

        using var wrongPassword = await authClient.PostAsJsonAsync("/api/auth/login",
            new { email = Email, password = "incorrect" });
        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);

        var token = await Login(authClient, Email, Password);
        authClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        leaveClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var profile = await authClient.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, profile.StatusCode);
        var user = await profile.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(Email, user.GetProperty("email").GetString());
        Assert.Equal("Employee", user.GetProperty("role").GetString());

        using var forbidden = await leaveClient.GetAsync("/test/authentication/manager");
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        using var signedIn = await leaveClient.GetAsync("/test/authentication/signed-in");
        Assert.Equal(HttpStatusCode.OK, signedIn.StatusCode);
    }

    [Fact]
    public async Task ManagerSeedIsRepeatableAndManagerCanAccessBothHosts()
    {
        await using var scope = auth.Services.CreateAsyncScope();
        var seeder = scope.ServiceProvider.GetRequiredService<ManagerSeeder>();
        await seeder.SeedAsync(ManagerEmail, "Unused-Demo-Password84!");

        using var authClient = auth.CreateClient();
        using var leaveClient = leave.CreateClient();
        var token = await Login(authClient, ManagerEmail, ManagerPassword);
        authClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        leaveClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var profile = await authClient.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, profile.StatusCode);
        var user = await profile.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Manager", user.GetProperty("role").GetString());
        using var manager = await leaveClient.GetAsync("/test/authentication/manager");
        Assert.Equal(HttpStatusCode.OK, manager.StatusCode);

        await using var connection = new SqliteConnection(ConnectionString());
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM AspNetUsers WHERE Email = $email AND RemainingLeaveDays IS NULL";
        command.Parameters.AddWithValue("$email", ManagerEmail);
        Assert.Equal(1L, Assert.IsType<long>(await command.ExecuteScalarAsync()));
    }

    [Fact]
    public async Task ManagerSetupRejectsAnExistingEmployeeEmail()
    {
        using var client = auth.CreateClient();
        using var registered = await client.PostAsJsonAsync("/api/auth/register",
            new { name = "Demo Employee", email = Email, password = Password });
        Assert.Equal(HttpStatusCode.Created, registered.StatusCode);

        await using var scope = auth.Services.CreateAsyncScope();
        var seeder = scope.ServiceProvider.GetRequiredService<ManagerSeeder>();
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => seeder.SeedAsync(Email, Password));
        Assert.Contains("non-manager account", error.Message);

        var token = await Login(client, Email, Password);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var profile = await client.GetAsync("/api/auth/me");
        var user = await profile.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Employee", user.GetProperty("role").GetString());
    }

    [Fact]
    public async Task FailedRoleAssignmentRollsBackTheEmployee()
    {
        await using var scope = auth.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<LeaveDbContext>();
        await context.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER RejectRoleAssignment BEFORE INSERT ON AspNetUserRoles
            BEGIN
                SELECT RAISE(ABORT, 'Role assignment failed in test');
            END
            """);

        var service = scope.ServiceProvider.GetRequiredService<AuthService>();
        await Assert.ThrowsAsync<DbUpdateException>(() =>
            service.RegisterAsync("Demo Employee", Email, Password, CancellationToken.None));

        Assert.False(await context.Users.AnyAsync(user => user.Email == Email));
    }

    [Fact]
    public async Task BothHostsRejectMalformedBearerTokens()
    {
        using var authClient = auth.CreateClient();
        using var leaveClient = leave.CreateClient();
        authClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "invalid");
        leaveClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "invalid");
        using var profile = await authClient.GetAsync("/api/auth/me");
        using var manager = await leaveClient.GetAsync("/test/authentication/manager");
        Assert.Equal(HttpStatusCode.Unauthorized, profile.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, manager.StatusCode);
    }

    [Theory]
    [InlineData("signature")]
    [InlineData("issuer")]
    [InlineData("audience")]
    [InlineData("expiry")]
    [InlineData("algorithm")]
    public async Task BothHostsRejectInvalidTokenProperties(string invalidProperty)
    {
        using var authClient = auth.CreateClient();
        using var leaveClient = leave.CreateClient();
        var valid = await Login(authClient, ManagerEmail, ManagerPassword);
        var subject = new JsonWebToken(valid).Subject;
        var now = DateTime.UtcNow;
        var key = invalidProperty == "signature"
            ? RandomNumberGenerator.GetBytes(64)
            : Encoding.UTF8.GetBytes(signingKey);
        var algorithm = invalidProperty == "algorithm" ? SecurityAlgorithms.HmacSha384 : SecurityAlgorithms.HmacSha256;
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = invalidProperty == "issuer" ? "Unexpected.Auth" : Issuer,
            Audience = invalidProperty == "audience" ? "Unexpected.Api" : Audience,
            Claims = new Dictionary<string, object> { ["sub"] = subject, ["role"] = "Manager" },
            IssuedAt = now.AddMinutes(-10),
            NotBefore = now.AddMinutes(-10),
            Expires = invalidProperty == "expiry" ? now.AddMinutes(-1) : now.AddMinutes(5),
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), algorithm)
        };
        var token = new JsonWebTokenHandler().CreateToken(descriptor);
        authClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        leaveClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var profile = await authClient.GetAsync("/api/auth/me");
        using var manager = await leaveClient.GetAsync("/test/authentication/manager");
        Assert.Equal(HttpStatusCode.Unauthorized, profile.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, manager.StatusCode);
    }

    private static async Task<string> Login(HttpClient client, string email, string password)
    {
        using var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        var login = await response.Content.ReadFromJsonAsync<JsonElement>();
        return login.GetProperty("accessToken").GetString()!;
    }

    private string ConnectionString() => new SqliteConnectionStringBuilder
    {
        DataSource = DatabasePath,
        ForeignKeys = true
    }.ToString();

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
                    ["Jwt:Issuer"] = Issuer,
                    ["Jwt:Audience"] = Audience,
                    ["Jwt:SigningKey"] = signingKey
                });
            });

            if (typeof(TProgram) == typeof(Leave.Api.Program))
            {
                builder.ConfigureServices(services => services.AddControllers()
                    .AddApplicationPart(typeof(ManagerTestController).Assembly));
            }
        });
    }
}

[ApiController]
[Route("test/authentication")]
public sealed class ManagerTestController : ControllerBase
{
    [HttpGet("manager")]
    [Authorize(Roles = "Manager")]
    public IActionResult Manager() => Ok();

    [HttpGet("signed-in")]
    public IActionResult SignedIn() => Ok();
}
