using System.ComponentModel.DataAnnotations;
using Application.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Auth.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(AuthService authentication) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("register")]
    [ProducesResponseType<AuthUser>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var result = await authentication.RegisterAsync(
            request.Name, request.Email, request.Password, cancellationToken);

        return result.Status switch
        {
            RegistrationStatus.Created => StatusCode(StatusCodes.Status201Created, result.User),
            RegistrationStatus.DuplicateEmail => Problem(
                statusCode: StatusCodes.Status409Conflict, title: "An account already uses this email."),
            RegistrationStatus.Invalid => BadRequest(new ValidationProblemDetails(
                new Dictionary<string, string[]> { ["registration"] = result.Errors! })),
            _ => throw new InvalidOperationException("Unknown registration outcome.")
        };
    }

    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var token = await authentication.LoginAsync(request.Email, request.Password);
        return token is null
            ? Unauthorized()
            : Ok(new LoginResponse(token.Value, token.ExpiresAt));
    }

    [HttpGet("me")]
    [ProducesResponseType<AuthUser>(StatusCodes.Status200OK)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Me()
    {
        var userId = User.Identity?.Name;
        var user = string.IsNullOrEmpty(userId) ? null : await authentication.GetUserAsync(userId);
        return user is null ? Unauthorized() : Ok(user);
    }

    [AllowAnonymous]
    [HttpGet("public")]
    public PublicInfoResponse Public() => new("Employee Leave Management API");
}

public sealed record RegisterRequest(
    [Required, StringLength(100)] string Name,
    [Required, EmailAddress, StringLength(254)] string Email,
    [Required, StringLength(128, MinimumLength = 8)] string Password);

public sealed record LoginRequest(
    [Required, EmailAddress, StringLength(254)] string Email,
    [Required, StringLength(128)] string Password);

public sealed record LoginResponse(string AccessToken, DateTimeOffset ExpiresAt);

public sealed record PublicInfoResponse(string Message);
