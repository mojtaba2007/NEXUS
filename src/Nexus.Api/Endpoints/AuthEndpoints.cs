using System.Globalization;
using Nexus.Application.Identity;

namespace Nexus.Api.Endpoints;

public sealed record RequestOtpRequest(string? PhoneNumber);

public sealed record VerifyOtpRequest(string? PhoneNumber, string? Code);

public sealed record AccessTokenResponse(string AccessToken, int ExpiresInSeconds);

internal static class AuthEndpoints
{
    private const string RefreshCookieName = "nexus_refresh";
    private const string RefreshCookiePath = "/api/auth";

    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var auth = endpoints.MapGroup("/api/auth").RequireRateLimiting("auth");
        auth.MapPost("/otp/request", RequestOtpAsync);
        auth.MapPost("/otp/verify", VerifyOtpAsync);
        auth.MapPost("/refresh", RefreshAsync);
        auth.MapPost("/logout", LogoutAsync);

        endpoints.MapGet("/api/me", GetMeAsync).RequireAuthorization();
        return endpoints;
    }

    private static async Task<IResult> RequestOtpAsync(
        RequestOtpRequest request, AuthService auth, HttpContext http, CancellationToken cancellationToken)
    {
        var result = await auth.RequestOtpAsync(request.PhoneNumber, cancellationToken);

        switch (result.Status)
        {
            case OtpRequestStatus.Sent:
                return Results.Accepted();
            case OtpRequestStatus.RateLimited:
                var seconds = Math.Ceiling(result.RetryAfter?.TotalSeconds ?? 1);
                http.Response.Headers.RetryAfter = seconds.ToString(CultureInfo.InvariantCulture);
                return Results.Problem(statusCode: StatusCodes.Status429TooManyRequests, title: "Too many code requests. Try again later.");
            default:
                return Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: "Phone number is invalid.");
        }
    }

    private static async Task<IResult> VerifyOtpAsync(
        VerifyOtpRequest request, AuthService auth, HttpContext http, CancellationToken cancellationToken) =>
        ToResponse(await auth.VerifyOtpAsync(request.PhoneNumber, request.Code, cancellationToken), http);

    private static async Task<IResult> RefreshAsync(
        AuthService auth, HttpContext http, CancellationToken cancellationToken) =>
        ToResponse(await auth.RefreshAsync(http.Request.Cookies[RefreshCookieName], cancellationToken), http);

    private static async Task<IResult> LogoutAsync(
        AuthService auth, HttpContext http, CancellationToken cancellationToken)
    {
        await auth.LogoutAsync(http.Request.Cookies[RefreshCookieName], cancellationToken);
        http.Response.Cookies.Delete(RefreshCookieName, new CookieOptions { Path = RefreshCookiePath });
        return Results.NoContent();
    }

    private static async Task<IResult> GetMeAsync(
        System.Security.Claims.ClaimsPrincipal principal, AuthService auth, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(principal.FindFirst("sub")?.Value, out var userId))
        {
            return Results.Unauthorized();
        }

        var profile = await auth.GetProfileAsync(userId, cancellationToken);
        return profile is null ? Results.Unauthorized() : Results.Ok(profile);
    }

    private static IResult ToResponse(AuthResult result, HttpContext http)
    {
        if (result.Tokens is not { } tokens)
        {
            http.Response.Cookies.Delete(RefreshCookieName, new CookieOptions { Path = RefreshCookiePath });
            return Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Invalid or expired credentials.");
        }

        var secure = !http.RequestServices.GetRequiredService<IHostEnvironment>().IsDevelopment();
        http.Response.Cookies.Append(RefreshCookieName, tokens.RefreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = secure,
            SameSite = SameSiteMode.Strict,
            Path = RefreshCookiePath,
            Expires = tokens.RefreshTokenExpiresAtUtc,
            IsEssential = true,
        });

        var expiresIn = (int)(tokens.AccessTokenExpiresAtUtc - TimeProvider.System.GetUtcNow()).TotalSeconds;
        return Results.Ok(new AccessTokenResponse(tokens.AccessToken, Math.Max(expiresIn, 0)));
    }
}
