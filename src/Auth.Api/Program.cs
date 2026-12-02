using Infrastructure;
using Infrastructure.Authentication;

namespace Auth.Api;

public sealed class Program
{
    public static async Task Main(string[] args)
    {
        var seedManager = args is ["--seed-manager"];
        var builder = WebApplication.CreateBuilder(seedManager ? [] : args);
        builder.Services.AddControllers();
        builder.Services.AddLeavePersistence(builder.Configuration);
        builder.Services.AddIdentityUseCases();
        builder.Services.AddLeaveBearerAuthentication(builder.Configuration);

        if (builder.Environment.IsDevelopment())
        {
            builder.Services.AddCors(options =>
            {
                var origin = builder.Configuration.GetRequiredSection("Cors:AllowedOrigin").Value!;
                options.AddDefaultPolicy(policy =>
                    policy.WithOrigins(origin).AllowAnyHeader().AllowAnyMethod());
            });
        }

        var app = builder.Build();

        if (seedManager)
        {
            await using var seedApp = app;
            var email = seedApp.Configuration["SeedManager:Email"];
            var password = seedApp.Configuration["SeedManager:Password"];
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                throw new InvalidOperationException("Set SeedManager:Email and SeedManager:Password before seeding.");
            }

            await using var scope = seedApp.Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<ManagerSeeder>().SeedAsync(email, password);
            Console.WriteLine("Manager setup completed.");
            return;
        }

        if (app.Environment.IsDevelopment())
        {
            app.UseCors();
        }

        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();
        await app.RunAsync();
    }
}
