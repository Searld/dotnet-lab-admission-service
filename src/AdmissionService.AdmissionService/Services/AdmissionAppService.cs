using AdmissionService.AdmissionService.Abstractions;
using AdmissionService.AdmissionService.Clients;
using AdmissionService.AdmissionService.Data;
using AdmissionService.AdmissionService.DTOs;
using AdmissionService.AdmissionService.Entities;
using AdmissionService.AdmissionService.Exceptions;
using AdmissionService.AdmissionService.Options;
using AdmissionService.Shared.Events;
using AdmissionService.Shared.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AdmissionService.AdmissionService.Services;

public class AdmissionAppService(
    AdmissionDbContext dbContext,
    IDictionaryApiClient dictionaryApiClient,
    IUserApiClient userApiClient,
    ProgramSelectionValidator programSelectionValidator,
    IMessagePublisher messagePublisher,
    IOptions<AdmissionSettings> admissionSettings) : IAdmissionService
{
    public async Task<AdmissionDto> GetOrCreateMyAdmissionAsync(Guid applicantUserId, CancellationToken cancellationToken = default)
    {
        var admission = await dbContext.Admissions
            .Include(a => a.SelectedPrograms)
            .FirstOrDefaultAsync(a => a.ApplicantUserId == applicantUserId, cancellationToken);

        if (admission is not null)
            return MapAdmission(admission);

        admission = new AdmissionApplication { ApplicantUserId = applicantUserId };
        dbContext.Admissions.Add(admission);
        await dbContext.SaveChangesAsync(cancellationToken);
        return MapAdmission(admission);
    }

    public async Task<AdmissionDto> GetMyAdmissionAsync(Guid applicantUserId, CancellationToken cancellationToken = default)
    {
        var admission = await GetAdmissionByApplicantAsync(applicantUserId, cancellationToken);
        return MapAdmission(admission);
    }

    public async Task<AdmissionDto> AddProgramAsync(
        Guid applicantUserId,
        AddProgramRequest request,
        CancellationToken cancellationToken = default)
    {
        var admission = await GetAdmissionByApplicantAsync(applicantUserId, cancellationToken);
        
        if (!admission.IsEditable)
            throw new ForbiddenException("Admission is closed for editing");

        if (admission.SelectedPrograms.Any(p => p.ProgramId == request.ProgramId))
            throw new ConflictException("Program is already selected");

        if (admission.SelectedPrograms.Count >= admissionSettings.Value.MaxSelectedPrograms)
            throw new ValidationException($"Cannot select more than {admissionSettings.Value.MaxSelectedPrograms} programs");

        var program = await dictionaryApiClient.GetProgramByIdAsync(request.ProgramId, cancellationToken)
                      ?? throw new EntityNotFoundException("Program", request.ProgramId);

        await programSelectionValidator.ValidateProgramAdditionAsync(admission, program, cancellationToken);

        var nextPriority = admission.SelectedPrograms.Count == 0
            ? 1
            : admission.SelectedPrograms.Max(p => p.Priority) + 1;

        admission.SelectedPrograms.Add(new SelectedProgram
        {
            AdmissionApplicationId = admission.Id,
            ProgramId = program.Id,
            EducationLevelId = program.EducationLevel!.Id,
            ProgramName = program.Name,
            ProgramCode = program.Code,
            FacultyId = program.Faculty!.Id,
            FacultyName = program.Faculty.Name,
            EducationLevelName = program.EducationLevel.Name,
            Priority = nextPriority
        });

        admission.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return MapAdmission(admission);
    }

    public async Task<AdmissionDto> RemoveProgramAsync(
        Guid applicantUserId,
        Guid selectedProgramId,
        CancellationToken cancellationToken = default)
    {
        var admission = await GetAdmissionByApplicantAsync(applicantUserId, cancellationToken);
        
        if (!admission.IsEditable)
            throw new ForbiddenException("Admission is closed for editing");

        var program = admission.SelectedPrograms.FirstOrDefault(p => p.Id == selectedProgramId)
                      ?? throw new EntityNotFoundException("SelectedProgram", selectedProgramId);

        admission.SelectedPrograms.Remove(program);
        ReorderPriorities(admission);
        admission.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return MapAdmission(admission);
    }

    public async Task<AdmissionDto> UpdateProgramPriorityAsync(
        Guid applicantUserId,
        Guid selectedProgramId,
        UpdateProgramPriorityRequest request,
        CancellationToken cancellationToken = default)
    {
        var admission = await GetAdmissionByApplicantAsync(applicantUserId, cancellationToken);
        
        if (!admission.IsEditable)
            throw new ForbiddenException("Admission is closed for editing");

        if (request.Priority < 1 || request.Priority > admission.SelectedPrograms.Count)
            throw new ValidationException($"Priority must be between 1 and {admission.SelectedPrograms.Count}");

        var program = admission.SelectedPrograms.FirstOrDefault(p => p.Id == selectedProgramId)
                      ?? throw new EntityNotFoundException("SelectedProgram", selectedProgramId);

        if (program.Priority == request.Priority)
            return MapAdmission(admission);

        ShiftPriorities(admission.SelectedPrograms, program.Id, program.Priority, request.Priority);
        admission.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return MapAdmission(admission);
    }

    public async Task<AdmissionDto> SetEducationDocumentLevelAsync(
        Guid applicantUserId,
        SetEducationDocumentLevelRequest request,
        CancellationToken cancellationToken = default)
    {
        var admission = await GetAdmissionByApplicantAsync(applicantUserId, cancellationToken);
        
        if (!admission.IsEditable)
            throw new ForbiddenException("Admission is closed for editing");
        
        await ValidateEducationLevelExistsAsync(request.EducationDocumentLevelId, cancellationToken);

        admission.EducationDocumentLevelId = request.EducationDocumentLevelId;
        admission.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return MapAdmission(admission);
    }

    public async Task<AdmissionDto> SetEducationDocumentLevelForApplicantAsync(
        Guid applicantUserId,
        Guid currentUserId,
        string role,
        SetEducationDocumentLevelRequest request,
        CancellationToken cancellationToken = default)
    {
        var admission = await GetAdmissionByApplicantAsync(applicantUserId, cancellationToken);
        EnsureCanEdit(admission, currentUserId, role);
        
        if (!admission.IsEditable)
            throw new ForbiddenException("Admission is closed for editing");
        
        await ValidateEducationLevelExistsAsync(request.EducationDocumentLevelId, cancellationToken);

        admission.EducationDocumentLevelId = request.EducationDocumentLevelId;
        admission.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return MapAdmission(admission);
    }

    public async Task<AdmissionDto> GetAdmissionAsync(
        Guid admissionId,
        Guid currentUserId,
        string role,
        string? accessToken,
        CancellationToken cancellationToken = default)
    {
        var admission = await dbContext.Admissions
            .AsNoTracking()
            .Include(a => a.SelectedPrograms)
            .FirstOrDefaultAsync(a => a.Id == admissionId, cancellationToken)
            ?? throw new EntityNotFoundException("Admission", admissionId);

        EnsureCanView(admission, currentUserId, role);
        return MapAdmission(admission);
    }

    public async Task<AdmissionDto> GetAdmissionByApplicantUserIdAsync(
        Guid applicantUserId,
        Guid currentUserId,
        string role,
        CancellationToken cancellationToken = default)
    {
        var admission = await GetAdmissionByApplicantAsync(applicantUserId, cancellationToken);
        EnsureCanView(admission, currentUserId, role);
        return MapAdmission(admission);
    }

    public async Task<AdmissionPagedListDto> GetAdmissionsAsync(
        Guid currentUserId,
        string role,
        AdmissionListQuery query,
        string? accessToken = null,
        CancellationToken cancellationToken = default)
    {
        if (role is not ("Manager" or "HeadManager" or "Administrator"))
            throw new ForbiddenException();

        var baseQuery = BuildAdmissionsQuery(currentUserId, role, query);

        if (string.IsNullOrWhiteSpace(query.NameSearch) || string.IsNullOrEmpty(accessToken))
        {
            var total = await baseQuery.CountAsync(cancellationToken);
            var items = await baseQuery
                .Skip((query.Page - 1) * query.Size)
                .Take(query.Size)
                .ToListAsync(cancellationToken);

            return new AdmissionPagedListDto
            {
                Items = items.Select(MapListItem).ToList(),
                Pagination = new PageInfoDto { Current = query.Page, Size = query.Size, Count = total }
            };
        }

        // Cross-service name search: load all matching IDs, filter by name
        var allAdmissions = await baseQuery.ToListAsync(cancellationToken);
        var search = query.NameSearch.Trim().ToLowerInvariant();
        var filtered = new List<AdmissionApplication>();

        foreach (var admission in allAdmissions)
        {
            var profile = await userApiClient.GetUserProfileAsync(admission.ApplicantUserId, accessToken, cancellationToken);
            if (profile is null) continue;

            var fullName = $"{profile.LastName} {profile.FirstName} {profile.Patronymic}".ToLowerInvariant();
            if (fullName.Contains(search) || profile.Email.Contains(search, StringComparison.OrdinalIgnoreCase))
                filtered.Add(admission);
        }

        var pagedItems = filtered
            .Skip((query.Page - 1) * query.Size)
            .Take(query.Size)
            .Select(MapListItem)
            .ToList();

        return new AdmissionPagedListDto
        {
            Items = pagedItems,
            Pagination = new PageInfoDto { Current = query.Page, Size = query.Size, Count = filtered.Count }
        };
    }

    public async Task<AdmissionDto> TakeAdmissionAsync(
        Guid admissionId,
        Guid managerId,
        CancellationToken cancellationToken = default)
    {
        var admission = await GetAdmissionAsync(admissionId, cancellationToken);

        if (admission.AssignedManagerId is not null)
            throw new ConflictException("Admission is already assigned to a manager");

        admission.AssignedManagerId = managerId;
        if (admission.Status == AdmissionStatus.Created)
            await ChangeStatusInternalAsync(admission, AdmissionStatus.UnderReview, cancellationToken);

        admission.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        await messagePublisher.PublishAsync(
            "admission.manager.assigned",
            new ManagerAssignedToAdmissionEvent(admission.Id, admission.ApplicantUserId, managerId, null, DateTime.UtcNow),
            cancellationToken);

        return MapAdmission(admission);
    }

    public async Task<AdmissionDto> ReleaseAdmissionAsync(
        Guid admissionId,
        Guid managerId,
        CancellationToken cancellationToken = default)
    {
        var admission = await GetAdmissionAsync(admissionId, cancellationToken);

        if (admission.AssignedManagerId != managerId)
            throw new ForbiddenException("You can only release admissions assigned to you");

        admission.AssignedManagerId = null;
        if (admission.Status == AdmissionStatus.UnderReview)
            admission.Status = AdmissionStatus.Created;

        admission.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return MapAdmission(admission);
    }

    public async Task<AdmissionDto> AssignManagerAsync(
        Guid admissionId,
        Guid managerId,
        CancellationToken cancellationToken = default)
    {
        var admission = await GetAdmissionAsync(admissionId, cancellationToken);

        if (admission.AssignedManagerId is not null)
            throw new ConflictException("Admission already has an assigned manager");

        admission.AssignedManagerId = managerId;
        if (admission.Status == AdmissionStatus.Created)
            admission.Status = AdmissionStatus.UnderReview;

        admission.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        await messagePublisher.PublishAsync(
            "admission.manager.assigned",
            new ManagerAssignedToAdmissionEvent(admission.Id, admission.ApplicantUserId, managerId, null, DateTime.UtcNow),
            cancellationToken);

        return MapAdmission(admission);
    }

    public async Task<AdmissionDto> RemoveProgramForAdmissionAsync(
        Guid admissionId,
        Guid selectedProgramId,
        Guid currentUserId,
        string role,
        CancellationToken cancellationToken = default)
    {
        var admission = await GetAdmissionAsync(admissionId, cancellationToken);
        EnsureCanEdit(admission, currentUserId, role);
        
        if (!admission.IsEditable)
            throw new ForbiddenException("Admission is closed for editing");

        var program = admission.SelectedPrograms.FirstOrDefault(p => p.Id == selectedProgramId)
                      ?? throw new EntityNotFoundException("SelectedProgram", selectedProgramId);

        admission.SelectedPrograms.Remove(program);
        ReorderPriorities(admission);
        admission.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return MapAdmission(admission);
    }

    public async Task<AdmissionDto> UpdateProgramPriorityForAdmissionAsync(
        Guid admissionId,
        Guid selectedProgramId,
        Guid currentUserId,
        string role,
        UpdateProgramPriorityRequest request,
        CancellationToken cancellationToken = default)
    {
        var admission = await GetAdmissionAsync(admissionId, cancellationToken);
        EnsureCanEdit(admission, currentUserId, role);
        
        if (!admission.IsEditable)
            throw new ForbiddenException("Admission is closed for editing");

        if (request.Priority < 1 || request.Priority > admission.SelectedPrograms.Count)
            throw new ValidationException($"Priority must be between 1 and {admission.SelectedPrograms.Count}");

        var program = admission.SelectedPrograms.FirstOrDefault(p => p.Id == selectedProgramId)
                      ?? throw new EntityNotFoundException("SelectedProgram", selectedProgramId);

        if (program.Priority == request.Priority)
            return MapAdmission(admission);

        ShiftPriorities(admission.SelectedPrograms, program.Id, program.Priority, request.Priority);
        admission.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return MapAdmission(admission);
    }

    public async Task<AdmissionDto> UpdateStatusAsync(
        Guid admissionId,
        Guid currentUserId,
        string role,
        UpdateAdmissionStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.TryParse<AdmissionStatus>(request.Status, out var newStatus))
            throw new ValidationException($"Invalid status: {request.Status}");

        var admission = await GetAdmissionAsync(admissionId, cancellationToken);
        EnsureCanEdit(admission, currentUserId, role);

        await ChangeStatusInternalAsync(admission, newStatus, cancellationToken);
        return MapAdmission(admission);
    }

    private async Task ChangeStatusInternalAsync(
        AdmissionApplication admission,
        AdmissionStatus newStatus,
        CancellationToken cancellationToken)
    {
        var oldStatus = admission.Status;
        if (oldStatus == newStatus) return;

        admission.Status = newStatus;
        admission.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        
        await messagePublisher.PublishAsync(
            "admission.status.changed",
            new AdmissionStatusChangedEvent(
                admission.Id,
                admission.ApplicantUserId,
                oldStatus.ToString(),
                newStatus.ToString(),
                DateTime.UtcNow),
            cancellationToken);    
    }

    private IQueryable<AdmissionApplication> BuildAdmissionsQuery(Guid currentUserId, string role, AdmissionListQuery query)
    {
        var q = dbContext.Admissions
            .AsNoTracking()
            .Include(a => a.SelectedPrograms)
            .AsQueryable();

        if (query.Status is not null && Enum.TryParse<AdmissionStatus>(query.Status, out var status))
            q = q.Where(a => a.Status == status);

        if (query.UnassignedOnly == true)
            q = q.Where(a => a.AssignedManagerId == null);

        if (query.AssignedToMeOnly == true && role == "Manager")
            q = q.Where(a => a.AssignedManagerId == currentUserId);

        if (query.ProgramId.HasValue)
            q = q.Where(a => a.SelectedPrograms.Any(p => p.ProgramId == query.ProgramId.Value));

        if (query.FacultyIds is { Count: > 0 })
            q = q.Where(a => a.SelectedPrograms.Any(p => query.FacultyIds.Contains(p.FacultyId)));

        var sortDesc = !string.Equals(query.SortOrder, "asc", StringComparison.OrdinalIgnoreCase);
        q = sortDesc
            ? q.OrderByDescending(a => a.UpdatedAt)
            : q.OrderBy(a => a.UpdatedAt);

        return q;
    }

    private async Task ValidateEducationLevelExistsAsync(int levelId, CancellationToken cancellationToken)
    {
        var levels = await dictionaryApiClient.GetEducationLevelsAsync(cancellationToken);
        if (levels.All(l => l.Id != levelId))
            throw new EntityNotFoundException("EducationLevel", levelId);
    }

    private async Task<AdmissionApplication> GetAdmissionByApplicantAsync(Guid applicantUserId, CancellationToken cancellationToken)
    {
        return await dbContext.Admissions
            .Include(a => a.SelectedPrograms)
            .FirstOrDefaultAsync(a => a.ApplicantUserId == applicantUserId, cancellationToken)
            ?? throw new EntityNotFoundException("Admission", applicantUserId);
    }

    private async Task<AdmissionApplication> GetAdmissionAsync(Guid admissionId, CancellationToken cancellationToken)
    {
        return await dbContext.Admissions
            .Include(a => a.SelectedPrograms)
            .FirstOrDefaultAsync(a => a.Id == admissionId, cancellationToken)
            ?? throw new EntityNotFoundException("Admission", admissionId);
    }

    private static void EnsureCanView(AdmissionApplication admission, Guid userId, string role)
    {
        if (role is "Manager" or "HeadManager" or "Administrator") return;
        if (role == "Applicant" && admission.ApplicantUserId == userId) return;
        throw new ForbiddenException();
    }

    private static void EnsureCanEdit(AdmissionApplication admission, Guid userId, string role)
    {
        if (role is "HeadManager" or "Administrator") return;
        if (role == "Manager" && admission.AssignedManagerId == userId) return;
        throw new ForbiddenException("You can only edit admissions assigned to you");
    }

    private static void ShiftPriorities(ICollection<SelectedProgram> programs, Guid targetId, int oldPriority, int newPriority)
    {
        foreach (var item in programs)
        {
            if (item.Id == targetId)
            {
                item.Priority = newPriority;
            }
            else if (oldPriority < newPriority && item.Priority > oldPriority && item.Priority <= newPriority)
            {
                item.Priority--;
            }
            else if (oldPriority > newPriority && item.Priority >= newPriority && item.Priority < oldPriority)
            {
                item.Priority++;
            }
        }
    }

    private static void ReorderPriorities(AdmissionApplication admission)
    {
        var ordered = admission.SelectedPrograms.OrderBy(p => p.Priority).ToList();
        for (var i = 0; i < ordered.Count; i++)
            ordered[i].Priority = i + 1;
    }

    private static AdmissionDto MapAdmission(AdmissionApplication admission) => new()
    {
        Id = admission.Id,
        ApplicantUserId = admission.ApplicantUserId,
        Status = admission.Status.ToString(),
        AssignedManagerId = admission.AssignedManagerId,
        EducationDocumentLevelId = admission.EducationDocumentLevelId,
        IsEditable = admission.IsEditable,
        CreatedAt = admission.CreatedAt,
        UpdatedAt = admission.UpdatedAt,
        SelectedPrograms = admission.SelectedPrograms
            .OrderBy(p => p.Priority)
            .Select(MapProgram)
            .ToList()
    };

    private static AdmissionListItemDto MapListItem(AdmissionApplication admission) => new()
    {
        Id = admission.Id,
        ApplicantUserId = admission.ApplicantUserId,
        Status = admission.Status.ToString(),
        AssignedManagerId = admission.AssignedManagerId,
        UpdatedAt = admission.UpdatedAt,
        SelectedPrograms = admission.SelectedPrograms
            .OrderBy(p => p.Priority)
            .Select(MapProgram)
            .ToList()
    };

    private static SelectedProgramDto MapProgram(SelectedProgram program) => new()
    {
        Id = program.Id,
        ProgramId = program.ProgramId,
        EducationLevelId = program.EducationLevelId,
        ProgramName = program.ProgramName,
        ProgramCode = program.ProgramCode,
        FacultyId = program.FacultyId,
        FacultyName = program.FacultyName,
        EducationLevelName = program.EducationLevelName,
        Priority = program.Priority
    };
}
