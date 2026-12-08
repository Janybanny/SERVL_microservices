using Microsoft.EntityFrameworkCore;
using SERVL_microservices.Data;
using SERVL_microservices.Models;

namespace SERVL_microservices.Repositories;

public interface IUserRepository
{
    Task<User?> FindByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<User?> FindByEmailAsync(string email, CancellationToken cancellationToken);
    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken);
    Task AddAsync(User user, CancellationToken cancellationToken);
    void Update(User user);
    void Delete(User user);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}

public sealed class UserRepository(UserDbContext database) : IUserRepository
{
    public Task<User?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
        database.Users.SingleOrDefaultAsync(user => user.Id == id, cancellationToken);

    public Task<User?> FindByEmailAsync(string email, CancellationToken cancellationToken) =>
        database.Users.SingleOrDefaultAsync(user => user.Email == email, cancellationToken);

    public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken) =>
        database.Users.AnyAsync(user => user.Id == id, cancellationToken);

    public Task AddAsync(User user, CancellationToken cancellationToken) =>
        database.Users.AddAsync(user, cancellationToken).AsTask();

    public void Update(User user) => database.Users.Update(user);

    public void Delete(User user) => database.Users.Remove(user);

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        database.SaveChangesAsync(cancellationToken);
}