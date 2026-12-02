using Infrastructure;
using Infrastructure.Authentication;
using Infrastructure.Documentation;

namespace Auth.Api;

public sealed class Program
{
    public static async Task Main(string[] args)
    {
        var seedManager = args is ["--seed-manager"];
        var seedDemo = args is ["--seed-demo"];
        var builder = WebApplication.CreateBuilder(seedManager || seedDemo ? [] : args);
        builder.Services.AddControllers();
        builder.Services.AddLeavePersistence(builder.Configuration);
        builder.Services.AddIdentityUseCases();
        builder.Services.AddLeaveBearerAuthentication(builder.Configuration);
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddScoped<DemoSeeder>();

        if (builder.Environment.IsDevelopment())
        {
            builder.Services.AddLeaveOpenApi();
            builder.Services.AddCors(options =>
            {
                var origin = builder.Configuration.GetRequiredSection("Cors:AllowedOrigin").Value!;
                options.AddDefaultPolicy(policy =>
                    policy.WithOrigins(origin).AllowAnyHeader().AllowAnyMethod());
            });
        }

        var app = builder.Build();

        if (seedManager || seedDemo)
        {
            await using var seedApp = app;
            await using var scope = seedApp.Services.CreateAsyncScope();
            if (seedDemo)
            {
                var demoPassword = seedApp.Configuration["SeedDemo:Password"];
                if (string.IsNullOrWhiteSpace(demoPassword))
                {
                    throw new InvalidOperationException("Set SeedDemo:Password before seeding demo data.");
                }

                var timeZone = TimeZoneInfo.FindSystemTimeZoneById(
                    seedApp.Configuration["Leave:BusinessTimeZone"]
                    ?? throw new InvalidOperationException("Leave:BusinessTimeZone is required."));
                await scope.ServiceProvider.GetRequiredService<DemoSeeder>().SeedAsync(demoPassword, timeZone);
                Console.WriteLine("Demo setup completed.");
                return;
            }

            var email = seedApp.Configuration["SeedManager:Email"];
            var password = seedApp.Configuration["SeedManager:Password"];
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                throw new InvalidOperationException("Set SeedManager:Email and SeedManager:Password before seeding.");
            }

            await scope.ServiceProvider.GetRequiredService<ManagerSeeder>().SeedAsync(email, password);
            Console.WriteLine("Manager setup completed.");
            return;
        }

        if (app.Environment.IsDevelopment())
        {
            app.UseCors();
            app.MapOpenApi().AllowAnonymous();
        }

        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();
        await app.RunAsync();
    }
}
