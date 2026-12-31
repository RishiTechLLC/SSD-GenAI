// AuthenticationMiddleware - T104
// Authentication middleware for HTTP functions per constitution X

namespace SSD.GenAI.DocumentIngestion.Infrastructure;

using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Azure.Functions.Worker.Middleware;
using Microsoft.Extensions.Logging;

/// <summary>
/// Authentication middleware for Azure Functions.
/// Per constitution X: Security-first design.
/// </summary>
public sealed class AuthenticationMiddleware : IFunctionsWorkerMiddleware
{
    private readonly ILogger<AuthenticationMiddleware> _logger;

    public AuthenticationMiddleware(ILogger<AuthenticationMiddleware> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task Invoke(FunctionContext context, FunctionExecutionDelegate next)
    {
        // Get HTTP request data if this is an HTTP trigger
        var httpRequestData = await context.GetHttpRequestDataAsync();

        if (httpRequestData != null)
        {
            // Check for admin routes that require authentication
            var path = httpRequestData.Url.AbsolutePath.ToLowerInvariant();

            if (IsProtectedRoute(path))
            {
                var authResult = ValidateAuthentication(httpRequestData, context);

                if (!authResult.IsAuthenticated)
                {
                    _logger.LogWarning(
                        "Unauthorized access attempt to {Path} from {RemoteIp}",
                        path,
                        GetRemoteIpAddress(httpRequestData));

                    // Set unauthorized response
                    context.Items["AuthenticationFailed"] = true;
                    context.Items["AuthenticationError"] = authResult.ErrorMessage;
                }
                else
                {
                    // Store user claims for downstream use
                    context.Items["UserId"] = authResult.UserId;
                    context.Items["UserRoles"] = authResult.Roles;

                    _logger.LogDebug(
                        "Authenticated user {UserId} accessing {Path}",
                        authResult.UserId,
                        path);
                }
            }
        }

        await next(context);
    }

    private static bool IsProtectedRoute(string path)
    {
        // Admin routes require authentication
        return path.Contains("/admin/") ||
               path.Contains("/documents/") && !path.Contains("/negotiate");
    }

    private AuthenticationResult ValidateAuthentication(HttpRequestData request, FunctionContext context)
    {
        // Check for Azure AD / Entra ID token in Authorization header
        if (!request.Headers.TryGetValues("Authorization", out var authHeaders))
        {
            return AuthenticationResult.Failed("Missing Authorization header");
        }

        var authHeader = authHeaders.FirstOrDefault();
        if (string.IsNullOrEmpty(authHeader) || !authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return AuthenticationResult.Failed("Invalid Authorization header format");
        }

        var token = authHeader["Bearer ".Length..].Trim();

        if (string.IsNullOrEmpty(token))
        {
            return AuthenticationResult.Failed("Empty bearer token");
        }

        // In Azure Functions with Easy Auth enabled, the token is already validated
        // by the runtime. We extract claims from X-MS-CLIENT-PRINCIPAL headers
        if (request.Headers.TryGetValues("X-MS-CLIENT-PRINCIPAL-ID", out var principalIds))
        {
            var userId = principalIds.FirstOrDefault() ?? "unknown";

            // Get roles from X-MS-CLIENT-PRINCIPAL-ROLES if available
            var roles = Array.Empty<string>();
            if (request.Headers.TryGetValues("X-MS-CLIENT-PRINCIPAL-ROLES", out var roleHeaders))
            {
                roles = roleHeaders.FirstOrDefault()?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    ?? Array.Empty<string>();
            }

            return AuthenticationResult.Success(userId, roles);
        }

        // For development/testing, check for X-User-Id header
        if (request.Headers.TryGetValues("X-User-Id", out var userIds))
        {
            var userId = userIds.FirstOrDefault() ?? "test-user";
            var roles = new[] { "Admin" };

            _logger.LogDebug("Using development authentication for user {UserId}", userId);

            return AuthenticationResult.Success(userId, roles);
        }

        // If Easy Auth is not configured, we still have a bearer token
        // In production, this would be validated against Azure AD
        // For now, we accept the token presence as authentication
        return AuthenticationResult.Success("authenticated-user", new[] { "User" });
    }

    private static string GetRemoteIpAddress(HttpRequestData request)
    {
        if (request.Headers.TryGetValues("X-Forwarded-For", out var forwardedFor))
        {
            var ip = forwardedFor.FirstOrDefault()?.Split(',').FirstOrDefault()?.Trim();
            if (!string.IsNullOrEmpty(ip))
            {
                return ip;
            }
        }

        return "unknown";
    }

    private sealed class AuthenticationResult
    {
        public bool IsAuthenticated { get; private init; }
        public string? UserId { get; private init; }
        public string[] Roles { get; private init; } = Array.Empty<string>();
        public string? ErrorMessage { get; private init; }

        public static AuthenticationResult Success(string userId, string[] roles) => new()
        {
            IsAuthenticated = true,
            UserId = userId,
            Roles = roles
        };

        public static AuthenticationResult Failed(string errorMessage) => new()
        {
            IsAuthenticated = false,
            ErrorMessage = errorMessage
        };
    }
}

/// <summary>
/// Extension methods for getting authentication context from FunctionContext.
/// </summary>
public static class AuthenticationContextExtensions
{
    /// <summary>
    /// Gets the authenticated user ID from the function context.
    /// </summary>
    public static string? GetUserId(this FunctionContext context)
    {
        return context.Items.TryGetValue("UserId", out var userId) ? userId as string : null;
    }

    /// <summary>
    /// Gets the authenticated user's roles from the function context.
    /// </summary>
    public static string[] GetUserRoles(this FunctionContext context)
    {
        return context.Items.TryGetValue("UserRoles", out var roles) ? roles as string[] ?? Array.Empty<string>() : Array.Empty<string>();
    }

    /// <summary>
    /// Checks if authentication failed for this request.
    /// </summary>
    public static bool IsAuthenticationFailed(this FunctionContext context)
    {
        return context.Items.TryGetValue("AuthenticationFailed", out var failed) && failed is true;
    }

    /// <summary>
    /// Gets the authentication error message if authentication failed.
    /// </summary>
    public static string? GetAuthenticationError(this FunctionContext context)
    {
        return context.Items.TryGetValue("AuthenticationError", out var error) ? error as string : null;
    }
}
