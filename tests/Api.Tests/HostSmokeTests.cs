using System.Net;
using System.Security.Cryptography;
using Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace Api.Tests;

public sealed class HostSmokeTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("relative.db")]
    public void BothHostsRejectInvalidDatabasePath(string? databasePath)
    {
        using var auth = CreateHost<Auth.Api.Program>(databasePath);
        using var leave = CreateHost<Leave.Api.Program>(databasePath);

        Assert.Contains("Database:Path must be an absolute SQLite file path.",
            Assert.Throws<OptionsValidationException>(() => auth.CreateClient()).Message);
        Assert.Contains("Database:Path must be an absolute SQLite file path.",
            Assert.Throws<OptionsValidationException>(() => leave.CreateClient()).Message);
    }

    [Fact]
    public async Task BothHostsRespondAndOpenTheSameSqliteFile()
    {
        var directory = Directory.CreateTempSubdirectory("leave-hosts-");

        try
        {
            var databasePath = Path.Combine(directory.FullName, "leave.db");
            using var auth = CreateHost<Auth.Api.Program>(databasePath, directory.CreateSubdirectory("auth").FullName);
            using var leave = CreateHost<Leave.Api.Program>(databasePath, directory.CreateSubdirectory("leave").FullName);

            using var authClient = auth.CreateClient();
            using var leaveClient = leave.CreateClient();
            using var authResponse = await authClient.GetAsync("/health");
            using var leaveResponse = await leaveClient.GetAsync("/health");

            Assert.Equal(HttpStatusCode.OK, authResponse.StatusCode);
            Assert.Equal(HttpStatusCode.OK, leaveResponse.StatusCode);
            Assert.Equal("Healthy", await authResponse.Content.ReadAsStringAsync());
            Assert.Equal("Healthy", await leaveResponse.Content.ReadAsStringAsync());

            var authDatabase = await ReadMainDatabasePath(auth.Services, databasePath);
            var leaveDatabase = await ReadMainDatabasePath(leave.Services, databasePath);

            Assert.True(Path.IsPathFullyQualified(authDatabase));
            Assert.Equal(authDatabase, leaveDatabase);
            Assert.True(File.Exists(databasePath));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private static WebApplicationFactory<TProgram> CreateHost<TProgram>(
        string? databasePath, string? contentRoot = null) where TProgram : class
    {
        return new WebApplicationFactory<TProgram>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");

            if (contentRoot is not null)
            {
                builder.UseContentRoot(contentRoot);
            }

            builder.ConfigureAppConfiguration((_, configuration) =>
            {
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Database:Path"] = databasePath,
                    ["Jwt:Issuer"] = "Test.Auth",
                    ["Jwt:Audience"] = "Test.Api",
                    ["Jwt:SigningKey"] = Convert.ToHexString(RandomNumberGenerator.GetBytes(32))
                });
            });
        });
    }

    private static async Task<string> ReadMainDatabasePath(IServiceProvider services, string expectedPath)
    {
        await using var scope = services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<LeaveDbContext>();
        var connection = Assert.IsType<SqliteConnection>(context.Database.GetDbConnection());
        Assert.Equal(expectedPath, connection.DataSource);
        await connection.OpenAsync();

        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "PRAGMA database_list";
            await using var reader = await command.ExecuteReaderAsync();

            Assert.True(await reader.ReadAsync());
            Assert.Equal("main", reader.GetString(1));
            return reader.GetString(2);
        }
        finally
        {
            SqliteConnection.ClearPool(connection);
        }
    }
}
