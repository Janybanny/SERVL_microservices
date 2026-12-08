using Microsoft.EntityFrameworkCore;
using SERVL_microservices.Models;

namespace SERVL_microservices.Data;

public sealed class UserDbContext(DbContextOptions<UserDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var user = modelBuilder.Entity<User>();
        user.HasKey(item => item.Id);
        user.Property(item => item.Email).HasMaxLength(320).IsRequired();
        user.HasIndex(item => item.Email).IsUnique();
        user.Property(item => item.PasswordHash).IsRequired();
        user.Property(item => item.SessionTokenHash).HasMaxLength(64);
    }
}