using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Routing;
using SERVL_microservices.Services;

namespace SERVL_microservices.Controllers;

public static class UserController
{
    public static IEndpointRouteBuilder MapUserEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var users = endpoints.MapGroup("/api/users").WithTags("Users");
        users.MapPost("/register", RegisterAsync).WithName("RegisterUser");
        users.MapPost("/login", LoginAsync).WithName("LoginUser");
        users.MapGet("/{id:guid}/exists", ExistsAsync).WithName("UserExists");
        users.MapGet("/{id:guid}/session", ValidateSessionAsync).WithName("ValidateUserSession");
        users.MapPut("/{id:guid}", UpdateAsync).WithName("UpdateUser");
        users.MapDelete("/{id:guid}", DeleteAsync).WithName("DeleteUser");
        return endpoints;
    }

    private static async Task<IResult> RegisterAsync(
        RegisterRequest request,
        UserService service,
        CancellationToken cancellationToken)
    {
        var errors = ValidateCredentials(request.Email, request.Password);
        if (errors.Count > 0)
        {
            return TypedResults.ValidationProblem(errors);
        }

        var user = await service.RegisterAsync(request.Email!, request.Password!, cancellationToken);
        return user is null
            ? TypedResults.Conflict(new { message = "A user with this email already exists." })
            : TypedResults.Created($"/api/users/{user.Id}", ToResponse(user));
    }

    private static async Task<IResult> LoginAsync(
        LoginRequest request,
        UserService service,
        CancellationToken cancellationToken)
    {
        var errors = ValidateCredentials(request.Email, request.Password);
        if (errors.Count > 0)
        {
            return TypedResults.ValidationProblem(errors);
        }

        var result = await service.LoginAsync(request.Email!, request.Password!, cancellationToken);
        return result is null
            ? TypedResults.Unauthorized()
            : TypedResults.Ok(result);
    }

    private static async Task<IResult> ExistsAsync(
        Guid id,
        UserService service,
        CancellationToken cancellationToken)
    {
        return TypedResults.Ok(new UserExistsResponse(
            id,
            await service.ExistsAsync(id, cancellationToken)));
    }

    private static async Task<IResult> ValidateSessionAsync(
        Guid id,
        HttpRequest request,
        UserService service,
        CancellationToken cancellationToken)
    {
        return await IsAuthenticatedAsync(id, request, service, cancellationToken)
            ? TypedResults.Ok(new SessionResponse(id, true))
            : TypedResults.Unauthorized();
    }

    private static async Task<IResult> UpdateAsync(
        Guid id,
        UpdateUserRequest request,
        HttpRequest httpRequest,
        UserService service,
        CancellationToken cancellationToken)
    {
        if (!await IsAuthenticatedAsync(id, httpRequest, service, cancellationToken))
        {
            return TypedResults.Unauthorized();
        }

        var errors = ValidateUpdate(request);
        if (errors.Count > 0)
        {
            return TypedResults.ValidationProblem(errors);
        }

        var result = await service.UpdateAsync(id, request.Email, request.Password, cancellationToken);
        return result.Status switch
        {
            UpdateUserStatus.NotFound => TypedResults.NotFound(),
            UpdateUserStatus.EmailAlreadyExists => TypedResults.Conflict(new
            {
                message = "A user with this email already exists."
            }),
            _ => TypedResults.Ok(ToResponse(result.User!))
        };
    }

    private static async Task<IResult> DeleteAsync(
        Guid id,
        HttpRequest request,
        UserService service,
        CancellationToken cancellationToken)
    {
        if (!await IsAuthenticatedAsync(id, request, service, cancellationToken))
        {
            return TypedResults.Unauthorized();
        }

        return await service.DeleteAsync(id, cancellationToken)
            ? TypedResults.NoContent()
            : TypedResults.NotFound();
    }

    private static async Task<bool> IsAuthenticatedAsync(
        Guid id,
        HttpRequest request,
        UserService service,
        CancellationToken cancellationToken)
    {
        var token = GetBearerToken(request);
        return token is not null && await service.ValidateSessionAsync(id, token, cancellationToken);
    }

    private static string? GetBearerToken(HttpRequest request)
    {
        if (!request.Headers.TryGetValue("Authorization", out var authorization))
        {
            return null;
        }

        const string prefix = "Bearer ";
        var value = authorization.ToString();
        return value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            ? value[prefix.Length..].Trim()
            : null;
    }

    private static Dictionary<string, string[]> ValidateCredentials(string? email, string? password)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(email) || !new EmailAddressAttribute().IsValid(email))
        {
            errors["email"] = ["A valid email address is required."];
        }

        if (string.IsNullOrWhiteSpace(password) || password.Length < 8)
        {
            errors["password"] = ["The password must contain at least 8 characters."];
        }

        return errors;
    }

    private static Dictionary<string, string[]> ValidateUpdate(UpdateUserRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.Email is null && request.Password is null)
        {
            errors["request"] = ["At least one of email or password is required."];
            return errors;
        }

        if (request.Email is not null &&
            (string.IsNullOrWhiteSpace(request.Email) || !new EmailAddressAttribute().IsValid(request.Email)))
        {
            errors["email"] = ["A valid email address is required."];
        }

        if (request.Password is not null && request.Password.Length < 8)
        {
            errors["password"] = ["The password must contain at least 8 characters."];
        }

        return errors;
    }

    private static UserResponse ToResponse(Models.User user) =>
        new(user.Id, user.Email, user.CreatedAtUtc);
}

public sealed record RegisterRequest(string? Email, string? Password);

public sealed record LoginRequest(string? Email, string? Password);

public sealed record UpdateUserRequest(string? Email, string? Password);

public sealed record UserResponse(Guid Id, string Email, DateTime CreatedAtUtc);

public sealed record UserExistsResponse(Guid UserId, bool Exists);

public sealed record SessionResponse(Guid UserId, bool Authenticated);