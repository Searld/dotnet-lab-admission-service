using AdmissionService.Shared.Events;
using AdmissionService.Shared.Messaging;
using AdmissionService.UserService.Abstractions;
using AdmissionService.UserService.Data;
using AdmissionService.UserService.DTOs;
using AdmissionService.UserService.Entities;
using AdmissionService.UserService.Entities.Enums;
using AdmissionService.UserService.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace AdmissionService.UserService.Services;

public class ManagerService(
    UserServiceDbContext dbContext,
    IMessagePublisher messagePublisher,
    ILogger<ManagerService> logger) : IManagerService
{
    public async Task<ManagerDto> CreateManagerAsync(CreateManagerRequest request, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Creating manager with email: {Email}", request.Email);

        if (await dbContext.Users.AnyAsync(u => u.Email == request.Email, cancellationToken))
            throw new EntityAlreadyExistsException("Manager", "Email", request.Email);

        if (!Enum.TryParse<UserRole>(request.Role, out var role) ||
            role is not (UserRole.Manager or UserRole.HeadManager))
            throw new ValidationException("Role must be Manager or HeadManager");

        var manager = new User
        {
            Email = request.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            FirstName = request.FirstName,
            LastName = request.LastName,
            Role = role,
            IsActive = true
        };

        dbContext.Users.Add(manager);
        await dbContext.SaveChangesAsync(cancellationToken);

        await messagePublisher.PublishAsync(
            EventRoutingKeys.ManagerCreated,
            new ManagerCreatedEvent(manager.Id, manager.Email, manager.FirstName, manager.LastName, manager.Role.ToString(), manager.CreatedAt),
            cancellationToken);

        logger.LogInformation("Manager created: {Email}", manager.Email);
        return new ManagerDto
        {
            Id = manager.Id,
            Email = manager.Email,
            FirstName = manager.FirstName,
            LastName = manager.LastName,
            Role = manager.Role.ToString(),
            CreatedAt = manager.CreatedAt
        };
    }

    public async Task<List<ManagerDto>> GetAllManagersAsync(CancellationToken cancellationToken = default)
    {
        var managers = await dbContext.Users
            .AsNoTracking()
            .Where(u => (u.Role == UserRole.Manager || u.Role == UserRole.HeadManager) && u.IsActive)
            .OrderBy(u => u.LastName).ThenBy(u => u.FirstName)
            .ToListAsync(cancellationToken);

        return managers.Select(manager=> new ManagerDto
        {
            Id = manager.Id,
            Email = manager.Email,
            FirstName = manager.FirstName,
            LastName = manager.LastName,
            Role = manager.Role.ToString(),
            CreatedAt = manager.CreatedAt
        }).ToList();
    }

    public async Task<ManagerDto> GetManagerByIdAsync(Guid managerId, CancellationToken cancellationToken = default)
    {
        var manager = await FindManagerAsync(managerId, cancellationToken)
                      ?? throw new EntityNotFoundException("Manager", managerId);

        return new ManagerDto
        {
            Id = manager.Id,
            Email = manager.Email,
            FirstName = manager.FirstName,
            LastName = manager.LastName,
            Role = manager.Role.ToString(),
            CreatedAt = manager.CreatedAt
        };
    }

    public async Task<ManagerDto> UpdateManagerAsync(Guid managerId, UpdateManagerRequest request, CancellationToken cancellationToken = default)
    {
        var manager = await FindManagerAsync(managerId, cancellationToken, track: true)
                      ?? throw new EntityNotFoundException("Manager", managerId);

        if (!string.IsNullOrEmpty(request.Email) && request.Email != manager.Email)
        {
            if (await dbContext.Users.AnyAsync(u => u.Email == request.Email && u.Id != managerId, cancellationToken))
                throw new EntityAlreadyExistsException("Manager", "Email", request.Email);

            manager.Email = request.Email;
        }

        if (!string.IsNullOrEmpty(request.FirstName)) manager.FirstName = request.FirstName;
        if (!string.IsNullOrEmpty(request.LastName)) manager.LastName = request.LastName;
        if (!string.IsNullOrEmpty(request.Password)) manager.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);

        manager.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        return new ManagerDto
        {
            Id = manager.Id,
            Email = manager.Email,
            FirstName = manager.FirstName,
            LastName = manager.LastName,
            Role = manager.Role.ToString(),
            CreatedAt = manager.CreatedAt
        };
    }

    public async Task DeactivateManagerAsync(Guid managerId, CancellationToken cancellationToken = default)
    {
        var manager = await FindManagerAsync(managerId, cancellationToken, track: true)
                      ?? throw new EntityNotFoundException("Manager", managerId);

        manager.IsActive = false;
        manager.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<User?> FindManagerAsync(Guid managerId, CancellationToken cancellationToken, bool track = false)
    {
        var query = track ? dbContext.Users : dbContext.Users.AsNoTracking();
        return await query.FirstOrDefaultAsync(u =>
            u.Id == managerId && u.IsActive &&
            (u.Role == UserRole.Manager || u.Role == UserRole.HeadManager), cancellationToken);
    }
    
}
