using AdmissionService.Shared;
using AdmissionService.UserService.Abstractions;
using AdmissionService.UserService.Clients;
using AdmissionService.UserService.Data;
using AdmissionService.UserService.DTOs;
using AdmissionService.UserService.Entities;
using AdmissionService.UserService.Entities.Enums;
using AdmissionService.UserService.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace AdmissionService.UserService.Services;

public class ProfileService(
    UserServiceDbContext dbContext,
    AdmissionApiClient admissionApiClient) : IProfileService
{
    public async Task<UserProfileDto> GetUserProfileAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId && u.IsActive, cancellationToken)
            ?? throw new EntityNotFoundException("User", userId);

        return MapProfile(user);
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

        await ChangeEmailIfRequestedAsync(user, request, editorUserId, cancellationToken);
        ApplyProfileChanges(user, request);
        await dbContext.SaveChangesAsync(cancellationToken);
        return MapProfile(user);
    }

    private async Task ChangeEmailIfRequestedAsync(
        User user, UpdateProfileRequest request, Guid editorUserId, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrEmpty(request.Email) && request.Email != user.Email)
        {
            if (user.Role != UserRole.Applicant && editorUserId != user.Id)
                throw new ForbiddenException("Only the account owner can change login email");

            if (await dbContext.Users.AnyAsync(u => u.Email == request.Email, cancellationToken))
                throw new EntityAlreadyExistsException("User", "Email", request.Email);

            user.Email = request.Email;
        }
    }

    private static void ApplyProfileChanges(User user, UpdateProfileRequest request)
    {
        if (!string.IsNullOrEmpty(request.FirstName)) user.FirstName = request.FirstName;
        if (!string.IsNullOrEmpty(request.LastName)) user.LastName = request.LastName;
        if (request.Patronymic is not null) user.Patronymic = request.Patronymic;
        if (!string.IsNullOrEmpty(request.PhoneNumber)) user.PhoneNumber = request.PhoneNumber;
        if (request.BirthDate.HasValue) user.BirthDate = request.BirthDate;
        if (!string.IsNullOrEmpty(request.Gender)) user.Gender = request.Gender;
        if (!string.IsNullOrEmpty(request.Citizenship)) user.Citizenship = request.Citizenship;

        user.UpdatedAt = DateTime.UtcNow;
    }

    private static UserProfileDto MapProfile(User user) => new()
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
