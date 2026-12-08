using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SERVL_microservices.Data;
using SERVL_microservices.Repositories;

namespace SERVL_microservices.Tests.Infrastructure;

public sealed class UserServiceFactory : WebApplicationFactory<Program>
{
    private readonly string databaseName = $"users-tests-{Guid.NewGuid():N}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            services.AddDbContext<UserDbContext>(options =>
                options.UseInMemoryDatabase(databaseName));
            services.AddScoped<IUserRepository, UserRepository>();
        });
    }
}
