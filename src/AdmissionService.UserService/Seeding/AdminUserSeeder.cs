using AdmissionService.UserService.Data;
using AdmissionService.UserService.Entities;
using AdmissionService.UserService.Entities.Enums;
using Microsoft.EntityFrameworkCore;

namespace AdmissionService.UserService.Seeding;

public class AdminUserSeeder(
    IServiceProvider serviceProvider,
    IConfiguration configuration,
    ILogger<AdminUserSeeder> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UserServiceDbContext>();

        await db.Database.MigrateAsync(cancellationToken);

        var email = configuration["Seed:AdminEmail"] ?? "admin@admission.local";
        if (await db.Users.AnyAsync(u => u.Email == email, cancellationToken))
            return;

        var password = configuration["Seed:AdminPassword"];
        if (string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException("Configure Seed:AdminPassword before creating the administrator.");
        db.Users.Add(new User
        {
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            FirstName = "System",
            LastName = "Administrator",
            Role = UserRole.Administrator,
            IsActive = true
        });

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Seeded administrator user {Email}", email);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
