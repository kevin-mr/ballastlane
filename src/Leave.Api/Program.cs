using Infrastructure;
using Infrastructure.Authentication;

namespace Leave.Api;

public sealed class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.Services.AddControllers();
        builder.Services.AddLeavePersistence(builder.Configuration);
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

        if (app.Environment.IsDevelopment())
        {
            app.UseCors();
        }

        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();
        app.Run();
    }
}
