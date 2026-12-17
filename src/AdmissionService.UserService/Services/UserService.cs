using AdmissionService.Shared;
using AdmissionService.Shared.Events;
using AdmissionService.Shared.Messaging;
using AdmissionService.UserService.Abstractions;
using AdmissionService.UserService.Clients;
using AdmissionService.UserService.Data;
using AdmissionService.UserService.DTOs;
using AdmissionService.UserService.Entities;
using AdmissionService.UserService.Entities.Enums;
using AdmissionService.UserService.Exceptions;
using AdmissionService.UserService.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AdmissionService.UserService.Services;

public class UserService(
    UserServiceDbContext dbContext,
    IJwtService jwtService,
    IMessagePublisher messagePublisher,
    AdmissionApiClient admissionApiClient,
    IOptions<JwtSettings> jwtSettings,
    ILogger<UserService> logger) : IUserService
{
    private readonly JwtSettings _jwtSettings = jwtSettings.Value;

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Attempting to register user with email: {Email}", request.Email);

        if (await dbContext.Users.AnyAsync(u => u.Email == request.Email, cancellationToken))
            throw new EntityAlreadyExistsException("User", "Email", request.Email);

        var user = new User
        {
            Email = request.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            FirstName = request.FirstName,
            LastName = request.LastName,
            Patronymic = request.Patronymic,
            Role = UserRole.Applicant
        };

        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync(cancellationToken);

        await messagePublisher.PublishAsync(
            EventRoutingKeys.UserRegistered,
            new UserRegisteredEvent(user.Id, user.Email, user.FirstName, user.LastName, user.CreatedAt),
            cancellationToken);

        logger.LogInformation("User registered: {Email}", user.Email);
        return await IssueAuthResponseAsync(user, cancellationToken);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Login attempt for: {Email}", request.Email);

        var user = await dbContext.Users.FirstOrDefaultAsync(u => u.Email == request.Email, cancellationToken);
        if (user == null || !user.IsActive || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            throw new UnauthorizedException("Invalid email or password");

        logger.LogInformation("User logged in: {Email}", user.Email);
        return await IssueAuthResponseAsync(user, cancellationToken);
    }

    public async Task<AuthResponse> RefreshTokenAsync(RefreshTokenRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(request.RefreshToken))
            throw new UnauthorizedException("Refresh token is required");

        var refreshToken = await dbContext.RefreshTokens
            .Include(rt => rt.User)
            .FirstOrDefaultAsync(rt => rt.Token == request.RefreshToken && !rt.IsRevoked, cancellationToken);

        if (refreshToken == null || refreshToken.IsExpired)
            throw new UnauthorizedException("Refresh token is invalid or expired");

        var user = refreshToken.User;
        if (user == null || !user.IsActive)
            throw new UnauthorizedException("User not found or inactive");

        refreshToken.Revoke(DateTime.UtcNow, "Token refreshed");
        await dbContext.SaveChangesAsync(cancellationToken);

        return await IssueAuthResponseAsync(user, cancellationToken);
    }

    private async Task<AuthResponse> IssueAuthResponseAsync(User user, CancellationToken cancellationToken)
    {
        return new AuthResponse
        {
            UserId = user.Id,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Role = user.Role.ToString(),
            AccessToken = jwtService.GenerateAccessToken(user),
            RefreshToken = await GenerateAndSaveRefreshTokenAsync(user.Id, cancellationToken),
            AccessTokenExpiresAt = DateTime.UtcNow.AddMinutes(_jwtSettings.ExpirationMinutes)
        };
    }

    public async Task<UserProfileDto> GetUserProfileAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId && u.IsActive, cancellationToken)
            ?? throw new EntityNotFoundException("User", userId);

        return new UserProfileDto
        {
            Id = user.Id,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Patronymic = user.Patronymic,
            PhoneNumber = user.PhoneNumber ?? string.Empty,
            BirthDate = user.BirthDate,
            Gender = user.Gender,
            Citizenship = user.Citizenship,
            Role = user.Role.ToString(),
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt
        };
    }

    public async Task<UserProfileDto> UpdateProfileAsync(
        Guid userId,
        UpdateProfileRequest request,
        Guid editorUserId,
        ActorRole editorRole,
        string? accessToken = null,
        CancellationToken cancellationToken = default)
    {
        var user = await dbContext.Users
            .FirstOrDefaultAsync(u => u.Id == userId && u.IsActive, cancellationToken)
            ?? throw new EntityNotFoundException("User", userId);

        if (editorRole is ActorRole.Manager or ActorRole.HeadManager or ActorRole.Administrator && user.Role != UserRole.Applicant)
            throw new ForbiddenException("staff have no permission for edit staff's profiles");

        await EnsureCanEditProfileAsync(user, editorUserId, editorRole, accessToken, cancellationToken);

        if (!string.IsNullOrEmpty(request.Email) && request.Email != user.Email)
        {
            if (user.Role != UserRole.Applicant && editorUserId != userId)
                throw new ForbiddenException("Only the account owner can change login email");

            if (await dbContext.Users.AnyAsync(u => u.Email == request.Email, cancellationToken))
                throw new EntityAlreadyExistsException("User", "Email", request.Email);

            user.Email = request.Email;
        }

        if (!string.IsNullOrEmpty(request.FirstName)) user.FirstName = request.FirstName;
        if (!string.IsNullOrEmpty(request.LastName)) user.LastName = request.LastName;
        if (request.Patronymic is not null) user.Patronymic = request.Patronymic;
        if (!string.IsNullOrEmpty(request.PhoneNumber)) user.PhoneNumber = request.PhoneNumber;
        if (request.BirthDate.HasValue) user.BirthDate = request.BirthDate;
        if (!string.IsNullOrEmpty(request.Gender)) user.Gender = request.Gender;
        if (!string.IsNullOrEmpty(request.Citizenship)) user.Citizenship = request.Citizenship;

        user.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        return new UserProfileDto
        {
            Id = user.Id,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Patronymic = user.Patronymic,
            PhoneNumber = user.PhoneNumber ?? string.Empty,
            BirthDate = user.BirthDate,
            Gender = user.Gender,
            Citizenship = user.Citizenship,
            Role = user.Role.ToString(),
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt
        };
    }

    public async Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken cancellationToken = default)
    {
        if (request.NewPassword != request.ConfirmPassword)
            throw new ValidationException("Passwords do not match");

        var user = await dbContext.Users
            .FirstOrDefaultAsync(u => u.Id == userId && u.IsActive, cancellationToken)
            ?? throw new EntityNotFoundException("User", userId);

        if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, user.PasswordHash))
            throw new ValidationException("Current password is incorrect");

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        user.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task RevokeRefreshTokenAsync(Guid userId, string refreshToken, string reason = "User logout", CancellationToken cancellationToken = default)
    {
        var token = await dbContext.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.UserId == userId && rt.Token == refreshToken && !rt.IsRevoked, cancellationToken);

        if (token is null) return;

        token.Revoke(DateTime.UtcNow, reason);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<string> GenerateAndSaveRefreshTokenAsync(Guid userId, CancellationToken cancellationToken)
    {
        var refreshToken = new RefreshToken
        {
            UserId = userId,
            Token = jwtService.GenerateRefreshToken(),
            ExpiresAt = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpirationDays)
        };

        dbContext.RefreshTokens.Add(refreshToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return refreshToken.Token;
    }

    private async Task EnsureCanEditProfileAsync(
        User user,
        Guid editorUserId,
        ActorRole editorRole,
        string? accessToken,
        CancellationToken cancellationToken)
    {
        if (user.Role != UserRole.Applicant)
            throw new ForbiddenException();

        var isOwner = editorUserId == user.Id;
        var canEditOthers = editorRole is ActorRole.Administrator or ActorRole.HeadManager;
        if (!isOwner && !canEditOthers)
            throw new ForbiddenException();

        if (string.IsNullOrEmpty(accessToken))
            throw new ForbiddenException("Access token is required");

        var admission = await LoadAdmissionForEditorAsync(user.Id, editorRole, accessToken, cancellationToken);
        if (admission is null)
            throw new ForbiddenException("Admission not found for applicant");

        if (!admission.IsEditable)
            throw new ForbiddenException("Admission is closed for editing");

        if (editorRole == ActorRole.Manager && admission.AssignedManagerId != editorUserId)
            throw new ForbiddenException("You can only edit applicants assigned to you");
    }

    private Task<AdmissionAccessDto?> LoadAdmissionForEditorAsync(
        Guid applicantId, ActorRole role, string accessToken, CancellationToken cancellationToken) =>
        role switch
        {
            ActorRole.Applicant => admissionApiClient.GetMyAdmissionAsync(accessToken, cancellationToken),
            ActorRole.Manager or ActorRole.HeadManager or ActorRole.Administrator =>
                admissionApiClient.GetByApplicantAsync(applicantId, accessToken, cancellationToken),
            _ => throw new ForbiddenException()
        };
}
