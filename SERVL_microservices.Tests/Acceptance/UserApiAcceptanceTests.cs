using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using SERVL_microservices.Tests.Infrastructure;

namespace SERVL_microservices.Tests.Acceptance;

public sealed class UserApiAcceptanceTests
{
    [Fact]
    public async Task UserLifecycleCanBeCompletedThroughTheHttpApi()
    {
        using var factory = new UserServiceFactory();
        using var client = factory.CreateClient();
        var email = $"user-{Guid.NewGuid():N}@example.com";

        var registerResponse = await client.PostAsJsonAsync(
            "/api/users/register",
            new { email, password = "password123" });
        Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);
        var user = await ReadJsonAsync<UserResponse>(registerResponse);

        var loginResponse = await client.PostAsJsonAsync(
            "/api/users/login",
            new { email, password = "password123" });
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var login = await ReadJsonAsync<LoginResponse>(loginResponse);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.Token);

        var existsResponse = await client.GetAsync($"/api/users/{user.Id}/exists");
        Assert.Equal(HttpStatusCode.OK, existsResponse.StatusCode);
        var exists = await ReadJsonAsync<UserExistsResponse>(existsResponse);
        Assert.True(exists.Exists);

        var sessionResponse = await client.GetAsync($"/api/users/{user.Id}/session");
        Assert.Equal(HttpStatusCode.OK, sessionResponse.StatusCode);
        var session = await ReadJsonAsync<SessionResponse>(sessionResponse);
        Assert.True(session.Authenticated);

        var updatedEmail = $"updated-{Guid.NewGuid():N}@example.com";
        var updateResponse = await client.PutAsJsonAsync(
            $"/api/users/{user.Id}",
            new { email = updatedEmail, password = "newpassword123" });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

        var oldSessionResponse = await client.GetAsync($"/api/users/{user.Id}/session");
        Assert.Equal(HttpStatusCode.Unauthorized, oldSessionResponse.StatusCode);

        var newLoginResponse = await client.PostAsJsonAsync(
            "/api/users/login",
            new { email = updatedEmail, password = "newpassword123" });
        Assert.Equal(HttpStatusCode.OK, newLoginResponse.StatusCode);
        var newLogin = await ReadJsonAsync<LoginResponse>(newLoginResponse);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", newLogin.Token);

        var deleteResponse = await client.DeleteAsync($"/api/users/{user.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var deletedExistsResponse = await client.GetAsync($"/api/users/{user.Id}/exists");
        var deletedExists = await ReadJsonAsync<UserExistsResponse>(deletedExistsResponse);
        Assert.False(deletedExists.Exists);
    }

    [Fact]
    public async Task AccountChangesRequireAnAuthenticatedSession()
    {
        using var factory = new UserServiceFactory();
        using var client = factory.CreateClient();
        var userId = Guid.NewGuid();

        var updateResponse = await client.PutAsJsonAsync(
            $"/api/users/{userId}",
            new { email = "updated@example.com" });
        var deleteResponse = await client.DeleteAsync($"/api/users/{userId}");

        Assert.Equal(HttpStatusCode.Unauthorized, updateResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, deleteResponse.StatusCode);
    }

    [Fact]
    public async Task InvalidRegistrationIsRejected()
    {
        using var factory = new UserServiceFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/users/register",
            new { email = "not-an-email", password = "short" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static async Task<T> ReadJsonAsync<T>(HttpResponseMessage response)
    {
        return await response.Content.ReadFromJsonAsync<T>()
            ?? throw new InvalidOperationException("The response did not contain valid JSON.");
    }

    private sealed record LoginResponse(Guid UserId, string Token, DateTime ExpiresAtUtc);
    private sealed record UserResponse(Guid Id, string Email, DateTime CreatedAtUtc);
    private sealed record UserExistsResponse(Guid UserId, bool Exists);
    private sealed record SessionResponse(Guid UserId, bool Authenticated);
}
