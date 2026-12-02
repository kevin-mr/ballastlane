using Application.Leave;
using Infrastructure.Authentication;
using Infrastructure.Leave;
using Microsoft.AspNetCore.Identity;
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

        services.AddDbContext<LeaveDbContext>((provider, options) =>
        {
            var database = provider.GetRequiredService<IOptions<DatabaseOptions>>().Value;
            var connection = new SqliteConnectionStringBuilder
            {
                DataSource = database.Path,
                ForeignKeys = true
            };

            options.UseSqlite(connection.ToString());
        });

        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                // The email also serves as the unique Identity username.
                options.User.AllowedUserNameCharacters = string.Empty;
                options.Password.RequiredLength = 8;
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<LeaveDbContext>();

        services.AddScoped<ILeaveRequests, SqliteLeaveRequests>();
        services.AddScoped<ILeaveReviews, SqliteLeaveRequests>();
        return services;
    }

    private sealed class DatabaseOptions
    {
        public string Path { get; set; } = string.Empty;
    }
}
