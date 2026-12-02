using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Api.Tests;

public sealed class OpenApiTests
{
    [Fact]
    public async Task AuthDocumentDistinguishesPublicAndProtectedOperations()
    {
        using var host = CreateHost<Auth.Api.Program>("Development");
        using var client = host.CreateClient();
        var document = await client.GetFromJsonAsync<JsonElement>("/openapi/v1.json");
        var paths = document.GetProperty("paths");

        Assert.Equal("bearer", document.GetProperty("components").GetProperty("securitySchemes")
            .GetProperty("Bearer").GetProperty("scheme").GetString());
        Assert.False(paths.GetProperty("/api/auth/login").GetProperty("post").TryGetProperty("security", out _));
        Assert.True(paths.GetProperty("/api/auth/me").GetProperty("get").GetProperty("security")[0]
            .TryGetProperty("Bearer", out _));
        using var anonymousMe = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousMe.StatusCode);
    }

    [Fact]
    public async Task LeaveDocumentDescribesVersionedDecisionsAndResponses()
    {
        using var host = CreateHost<Leave.Api.Program>("Development");
        using var client = host.CreateClient();
        var document = await client.GetFromJsonAsync<JsonElement>("/openapi/v1.json");
        var paths = document.GetProperty("paths");
        var approval = paths.GetProperty("/api/leave-requests/{id}/approve").GetProperty("post");

        Assert.Contains(approval.GetProperty("parameters").EnumerateArray(), parameter =>
            parameter.GetProperty("name").GetString() == "version" && parameter.GetProperty("required").GetBoolean());
        Assert.True(approval.GetProperty("responses").TryGetProperty("409", out _));
        Assert.True(approval.GetProperty("security")[0].TryGetProperty("Bearer", out _));
        Assert.True(paths.GetProperty("/api/leave-requests/{id}").GetProperty("delete")
            .GetProperty("responses").TryGetProperty("204", out _));
    }

    [Fact]
    public void NeitherHostMapsOpenApiInProduction()
    {
        using var auth = CreateHost<Auth.Api.Program>("Production");
        using var leave = CreateHost<Leave.Api.Program>("Production");
        foreach (var services in new[] { auth.Services, leave.Services })
        {
            var endpoints = services.GetRequiredService<EndpointDataSource>().Endpoints;
            Assert.DoesNotContain(endpoints.OfType<RouteEndpoint>(), endpoint =>
                endpoint.RoutePattern.RawText?.TrimStart('/').StartsWith("openapi/", StringComparison.Ordinal) is true);
        }
    }

    private static WebApplicationFactory<TProgram> CreateHost<TProgram>(string environment) where TProgram : class
        => new WebApplicationFactory<TProgram>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment);
            builder.ConfigureAppConfiguration((_, configuration) =>
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Database:Path"] = Path.Combine(Path.GetTempPath(), "leave-openapi.db"),
                    ["Jwt:SigningKey"] = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)),
                    ["Cors:AllowedOrigin"] = "http://localhost:4200"
                }));
        });
}
