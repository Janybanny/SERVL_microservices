using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;
using SERVL_microservices.Models;
using SERVL_microservices.Repositories;

namespace SERVL_microservices.Services;

public sealed record LoginResult(Guid UserId, string Token, DateTime ExpiresAtUtc);

public enum UpdateUserStatus
{
    Updated,
    NotFound,
    EmailAlreadyExists
}

public sealed record UpdateUserResult(UpdateUserStatus Status, User? User);

public sealed class UserService(IUserRepository users)
{
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromDays(1);

    public async Task<User?> RegisterAsync(string email, string password, CancellationToken cancellationToken)
    {
        var normalizedEmail = NormalizeEmail(email);
        if (await users.FindByEmailAsync(normalizedEmail, cancellationToken) is not null)
        {
            return null;
        }

        var user = new User
        {
            Email = normalizedEmail,
            PasswordHash = HashPassword(password)
        };

        await users.AddAsync(user, cancellationToken);
        await users.SaveChangesAsync(cancellationToken);
        return user;
    }

    public async Task<LoginResult?> LoginAsync(string email, string password, CancellationToken cancellationToken)
    {
        var user = await users.FindByEmailAsync(NormalizeEmail(email), cancellationToken);
        if (user is null || !VerifyPassword(password, user.PasswordHash))
        {
            return null;
        }

        var token = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var expiresAtUtc = DateTime.UtcNow.Add(SessionLifetime);
        user.SessionTokenHash = HashToken(token);
        user.SessionExpiresAtUtc = expiresAtUtc;
        await users.SaveChangesAsync(cancellationToken);

        return new LoginResult(user.Id, token, expiresAtUtc);
    }

    public Task<bool> ExistsAsync(Guid userId, CancellationToken cancellationToken) =>
        users.ExistsAsync(userId, cancellationToken);

    public async Task<UpdateUserResult> UpdateAsync(
        Guid userId,
        string? email,
        string? password,
        CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            return new UpdateUserResult(UpdateUserStatus.NotFound, null);
        }

        if (email is not null)
        {
            var normalizedEmail = NormalizeEmail(email);
            var existing = await users.FindByEmailAsync(normalizedEmail, cancellationToken);
            if (existing is not null && existing.Id != userId)
            {
                return new UpdateUserResult(UpdateUserStatus.EmailAlreadyExists, null);
            }

            user.Email = normalizedEmail;
        }

        if (password is not null)
        {
            user.PasswordHash = HashPassword(password);
            user.SessionTokenHash = null;
            user.SessionExpiresAtUtc = null;
        }

        users.Update(user);
        await users.SaveChangesAsync(cancellationToken);
        return new UpdateUserResult(UpdateUserStatus.Updated, user);
    }

    public async Task<bool> DeleteAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            return false;
        }

        users.Delete(user);
        await users.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> ValidateSessionAsync(
        Guid userId,
        string token,
        CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(userId, cancellationToken);
        if (user?.SessionTokenHash is null || user.SessionExpiresAtUtc is null)
        {
            return false;
        }

        if (user.SessionExpiresAtUtc <= DateTime.UtcNow)
        {
            user.SessionTokenHash = null;
            user.SessionExpiresAtUtc = null;
            await users.SaveChangesAsync(cancellationToken);
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(user.SessionTokenHash),
            Encoding.UTF8.GetBytes(HashToken(token)));
    }

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private static string HashPassword(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            100_000,
            HashAlgorithmName.SHA256,
            32);
        return $"{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }

    private static bool VerifyPassword(string password, string encodedHash)
    {
        var parts = encodedHash.Split(["."], 2, StringSplitOptions.None);
        if (parts.Length != 2)
        {
            return false;
        }

        try
        {
            var salt = Convert.FromBase64String(parts[0]);
            var expectedHash = Convert.FromBase64String(parts[1]);
            var actualHash = Rfc2898DeriveBytes.Pbkdf2(
                password,
                salt,
                100_000,
                HashAlgorithmName.SHA256,
                expectedHash.Length);
            return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}