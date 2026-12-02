using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Infrastructure;

public static class PersistenceRegistration
{
    public static IServiceCollection AddLeavePersistence(
        this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<DatabaseOptions>()
            .Bind(configuration.GetSection("Database"))
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.Path) && Path.IsPathFullyQualified(options.Path),
                "Database:Path must be an absolute SQLite file path.")
            .ValidateOnStart();

        return services.AddDbContext<LeaveDbContext>((provider, options) =>
        {
            var database = provider.GetRequiredService<IOptions<DatabaseOptions>>().Value;
            var connection = new SqliteConnectionStringBuilder
            {
                DataSource = database.Path,
                ForeignKeys = true
            };

            options.UseSqlite(connection.ToString());
        });
    }

    private sealed class DatabaseOptions
    {
        public string Path { get; set; } = string.Empty;
    }
}
