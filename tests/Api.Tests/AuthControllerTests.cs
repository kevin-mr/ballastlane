using Application.Authentication;
using Auth.Api.Controllers;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace Api.Tests;

public sealed class AuthControllerTests
{
    [Fact]
    public async Task RegisterReturnsValidationDetailsAndPreservesThePassword()
    {
        const string password = "  passed-through password  ";
        var controller = new AuthController(new AuthService(new RejectingStore(password), new UnusedIssuer()));

        var result = await controller.Register(
            new RegisterRequest(" Demo Employee ", " employee@example.test ", password),
            CancellationToken.None);

        var response = Assert.IsType<BadRequestObjectResult>(result);
        var problem = Assert.IsType<ValidationProblemDetails>(response.Value);
        Assert.Equal("Password rejected.", Assert.Single(problem.Errors["registration"]));
    }

    private sealed class RejectingStore(string expectedPassword) : IIdentityStore
    {
        public Task<RegistrationResult> CreateEmployeeAsync(
            string name, string email, string password, int initialLeaveDays, CancellationToken cancellationToken)
        {
            Assert.Equal("Demo Employee", name);
            Assert.Equal("employee@example.test", email);
            Assert.Equal(expectedPassword, password);
            Assert.Equal(20, initialLeaveDays);
            return Task.FromResult(new RegistrationResult(RegistrationStatus.Invalid, Errors: ["Password rejected."]));
        }

        public Task<AuthUser?> VerifyCredentialsAsync(string email, string password) => throw new NotSupportedException();

        public Task<AuthUser?> FindAsync(string userId) => throw new NotSupportedException();
    }

    private sealed class UnusedIssuer : IAccessTokenIssuer
    {
        public AccessToken Issue(AuthUser user) => throw new NotSupportedException();
    }
}
