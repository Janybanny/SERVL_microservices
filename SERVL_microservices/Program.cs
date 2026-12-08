using Microsoft.EntityFrameworkCore;
using Pomelo.EntityFrameworkCore.MySql.Infrastructure;
using SERVL_microservices.Controllers;
using SERVL_microservices.Data;
using SERVL_microservices.Repositories;
using SERVL_microservices.Services;

var builder = WebApplication.CreateBuilder(args);
var isTesting = builder.Environment.IsEnvironment("Testing");

if (!isTesting)
{
    var connectionString = builder.Configuration.GetConnectionString("UsersDb")
                           ?? throw new InvalidOperationException("Connection string UsersDb is missing.");

    builder.Services.AddDbContext<UserDbContext>(options =>
        options.UseMySql(connectionString, new MySqlServerVersion(new Version(8, 0, 0))));
    builder.Services.AddScoped<IUserRepository, UserRepository>();
}

builder.Services.AddScoped<UserService>();
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

if (!isTesting)
{
    using var scope = app.Services.CreateScope();
    var database = scope.ServiceProvider.GetRequiredService<UserDbContext>();
    database.Database.EnsureCreated();
}

app.MapGet("/health", () => TypedResults.Ok(new { status = "ok" }))
    .WithName("Health");
app.MapUserEndpoints();

app.Run();