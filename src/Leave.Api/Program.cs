using Application.Leave;
using Infrastructure;
using Infrastructure.Authentication;
using Infrastructure.Documentation;

namespace Leave.Api;

public sealed class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.Services.AddControllers();
        builder.Services.AddLeavePersistence(builder.Configuration);
        builder.Services.AddLeaveBearerAuthentication(builder.Configuration);
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton(_ => TimeZoneInfo.FindSystemTimeZoneById(
            builder.Configuration["Leave:BusinessTimeZone"]
            ?? throw new InvalidOperationException("Leave:BusinessTimeZone is required.")));
        builder.Services.AddScoped<LeaveRequestService>();
        builder.Services.AddScoped<LeaveReviewService>();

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

        if (app.Environment.IsDevelopment())
        {
            app.UseCors();
            app.MapOpenApi().AllowAnonymous();
        }

        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();
        app.Run();
    }
}
