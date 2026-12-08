using Microsoft.EntityFrameworkCore;
using SERVL_microservices.Data;
using SERVL_microservices.Repositories;
using SERVL_microservices.Services;

namespace SERVL_microservices.Tests.Unit;

public sealed class UserServiceTests
{
    [Fact]
    public async Task RegisterNormalizesEmailAndRejectsDuplicate()
    {
        await using var database = CreateDatabase();
        var service = CreateService(database);

        var user = await service.RegisterAsync(" User@Example.com ", "password123", CancellationToken.None);
        var duplicate = await service.RegisterAsync("user@example.com", "password456", CancellationToken.None);

        Assert.NotNull(user);
        Assert.Equal("user@example.com", user.Email);
        Assert.Null(duplicate);
        Assert.True(await service.ExistsAsync(user.Id, CancellationToken.None));
    }

    [Fact]
    public async Task UpdatingPasswordInvalidatesSessionAndDeletingRemovesUser()
    {
        await using var database = CreateDatabase();
        var service = CreateService(database);
        var user = await service.RegisterAsync("user@example.com", "password123", CancellationToken.None);
        var login = await service.LoginAsync("user@example.com", "password123", CancellationToken.None);

        Assert.NotNull(user);
        Assert.NotNull(login);

        var update = await service.UpdateAsync(
            user.Id,
            null,
            "newpassword123",
            CancellationToken.None);

        Assert.Equal(UpdateUserStatus.Updated, update.Status);
        Assert.False(await service.ValidateSessionAsync(user.Id, login.Token, CancellationToken.None));
        Assert.NotNull(await service.LoginAsync("user@example.com", "newpassword123", CancellationToken.None));

        Assert.True(await service.DeleteAsync(user.Id, CancellationToken.None));
        Assert.False(await service.ExistsAsync(user.Id, CancellationToken.None));
    }

    private static UserDbContext CreateDatabase()
    {
        var options = new DbContextOptionsBuilder<UserDbContext>()
            .UseInMemoryDatabase($"users-unit-tests-{Guid.NewGuid():N}")
            .Options;
        return new UserDbContext(options);
    }

    private static UserService CreateService(UserDbContext database) =>
        new(new UserRepository(database));
}
