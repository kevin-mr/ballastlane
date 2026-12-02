using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Infrastructure.Tests;

public sealed class SqliteConfigurationTests
{
    [Fact]
    public async Task OpensConfiguredFileAndEnforcesForeignKeys()
    {
        var directory = Directory.CreateTempSubdirectory("leave-sqlite-");
        var databasePath = Path.Combine(directory.FullName, "leave;demo.db");

        try
        {
            var configuration = new ConfigurationManager();
            configuration["Database:Path"] = databasePath;
            var services = new ServiceCollection();
            services.AddLeavePersistence(configuration);

            using var serviceProvider = services.BuildServiceProvider();
            await using var scope = serviceProvider.CreateAsyncScope();
            var context = scope.ServiceProvider.GetRequiredService<LeaveDbContext>();
            var connection = Assert.IsType<SqliteConnection>(context.Database.GetDbConnection());
            await connection.OpenAsync();

            try
            {
                await using var command = connection.CreateCommand();
                command.CommandText = "PRAGMA foreign_keys";

                Assert.Equal(1L, Assert.IsType<long>(await command.ExecuteScalarAsync()));
                Assert.True(File.Exists(databasePath));
            }
            finally
            {
                SqliteConnection.ClearPool(connection);
            }
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
