using AdmissionService.AdmissionService.Abstractions;
using AdmissionService.AdmissionService.Clients;
using AdmissionService.AdmissionService.Data;
using AdmissionService.AdmissionService.DTOs;
using AdmissionService.AdmissionService.Entities;
using AdmissionService.AdmissionService.Exceptions;
using AdmissionService.AdmissionService.Options;
using AdmissionService.Shared;
using AdmissionService.Shared.Events;
using AdmissionService.Shared.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AdmissionService.AdmissionService.Services;

public class AdmissionAppService(
    AdmissionDbContext dbContext,
    IDictionaryApiClient dictionaryApiClient,
    AdmissionQueries queries,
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
            return AdmissionMapper.MapAdmission(admission);

        admission = new AdmissionApplication { ApplicantUserId = applicantUserId };
        dbContext.Admissions.Add(admission);
        await dbContext.SaveChangesAsync(cancellationToken);
        return AdmissionMapper.MapAdmission(admission);
    }

    public async Task<AdmissionDto> GetMyAdmissionAsync(Guid applicantUserId, CancellationToken cancellationToken = default)
    {
        var admission = await GetAdmissionByApplicantAsync(applicantUserId, cancellationToken);
        return AdmissionMapper.MapAdmission(admission);
    }

    public async Task<AdmissionDto> AddProgramAsync(
        Guid applicantUserId,
        AddProgramRequest request,
        CancellationToken cancellationToken = default)
    {
        var admission = await GetAdmissionByApplicantAsync(applicantUserId, cancellationToken);
        
        if (!admission.IsEditable)
            throw new ForbiddenException("Admission is closed for editing");

        var limit = admissionSettings.Value.MaxSelectedPrograms;
        admission.EnsureCanAddProgram(request.ProgramId, limit);

        var program = await dictionaryApiClient.GetProgramByIdAsync(request.ProgramId, cancellationToken)
                      ?? throw new EntityNotFoundException("Program", request.ProgramId);

        await programSelectionValidator.ValidateProgramAdditionAsync(admission, program, cancellationToken);

        admission.AddProgram(new SelectedProgram
        {
            AdmissionApplicationId = admission.Id,
            ProgramId = program.Id,
            EducationLevelId = program.EducationLevel!.Id,
            ProgramName = program.Name,
            ProgramCode = program.Code,
            FacultyId = program.Faculty!.Id,
            FacultyName = program.Faculty.Name,
            EducationLevelName = program.EducationLevel.Name
        }, limit);

        admission.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return AdmissionMapper.MapAdmission(admission);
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

        admission.RemoveProgram(program);
        admission.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return AdmissionMapper.MapAdmission(admission);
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

        return await ApplyProgramPriorityAsync(admission, selectedProgramId, request.Priority, cancellationToken);
    }

    private async Task<AdmissionDto> ApplyProgramPriorityAsync(
        AdmissionApplication admission, Guid selectedProgramId, int priority, CancellationToken cancellationToken)
    {
        if (!admission.ChangePriority(selectedProgramId, priority))
            return AdmissionMapper.MapAdmission(admission);

        admission.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return AdmissionMapper.MapAdmission(admission);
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
        return AdmissionMapper.MapAdmission(admission);
    }

    public async Task<AdmissionDto> SetEducationDocumentLevelForApplicantAsync(
        Guid applicantUserId,
        ActorContext actor,
        SetEducationDocumentLevelRequest request,
        CancellationToken cancellationToken = default)
    {
        var admission = await GetAdmissionByApplicantAsync(applicantUserId, cancellationToken);
        EnsureCanEdit(admission, actor);
        
        if (!admission.IsEditable)
            throw new ForbiddenException("Admission is closed for editing");
        
        await ValidateEducationLevelExistsAsync(request.EducationDocumentLevelId, cancellationToken);

        admission.EducationDocumentLevelId = request.EducationDocumentLevelId;
        admission.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return AdmissionMapper.MapAdmission(admission);
    }

    public Task<AdmissionDto> GetAdmissionAsync(
        Guid admissionId, ActorContext actor, string? accessToken, CancellationToken cancellationToken = default) =>
        queries.GetAdmissionAsync(admissionId, actor, cancellationToken);

    public Task<AdmissionDto> GetAdmissionByApplicantUserIdAsync(
        Guid applicantUserId, ActorContext actor, CancellationToken cancellationToken = default) =>
        queries.GetAdmissionByApplicantUserIdAsync(applicantUserId, actor, cancellationToken);

    public Task<AdmissionPagedListDto> GetAdmissionsAsync(
        ActorContext actor, AdmissionListQuery query, string? accessToken = null, CancellationToken cancellationToken = default) =>
        queries.GetAdmissionsAsync(actor, query, accessToken, cancellationToken);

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
            EventRoutingKeys.ManagerAssigned,
            new ManagerAssignedToAdmissionEvent(admission.Id, admission.ApplicantUserId, managerId, null, DateTime.UtcNow),
            cancellationToken);

        return AdmissionMapper.MapAdmission(admission);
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
        return AdmissionMapper.MapAdmission(admission);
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
            EventRoutingKeys.ManagerAssigned,
            new ManagerAssignedToAdmissionEvent(admission.Id, admission.ApplicantUserId, managerId, null, DateTime.UtcNow),
            cancellationToken);

        return AdmissionMapper.MapAdmission(admission);
    }

    public async Task<AdmissionDto> RemoveProgramForAdmissionAsync(
        Guid admissionId,
        Guid selectedProgramId,
        ActorContext actor,
        CancellationToken cancellationToken = default)
    {
        var admission = await GetAdmissionAsync(admissionId, cancellationToken);
        EnsureCanEdit(admission, actor);
        
        if (!admission.IsEditable)
            throw new ForbiddenException("Admission is closed for editing");

        var program = admission.SelectedPrograms.FirstOrDefault(p => p.Id == selectedProgramId)
                      ?? throw new EntityNotFoundException("SelectedProgram", selectedProgramId);

        admission.RemoveProgram(program);
        admission.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return AdmissionMapper.MapAdmission(admission);
    }

    public async Task<AdmissionDto> UpdateProgramPriorityForAdmissionAsync(
        Guid admissionId,
        Guid selectedProgramId,
        ActorContext actor,
        UpdateProgramPriorityRequest request,
        CancellationToken cancellationToken = default)
    {
        var admission = await GetAdmissionAsync(admissionId, cancellationToken);
        EnsureCanEdit(admission, actor);
        
        if (!admission.IsEditable)
            throw new ForbiddenException("Admission is closed for editing");

        return await ApplyProgramPriorityAsync(admission, selectedProgramId, request.Priority, cancellationToken);
    }

    public async Task<AdmissionDto> UpdateStatusAsync(
        Guid admissionId,
        ActorContext actor,
        UpdateAdmissionStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.TryParse<AdmissionStatus>(request.Status, out var newStatus))
            throw new ValidationException($"Invalid status: {request.Status}");

        var admission = await GetAdmissionAsync(admissionId, cancellationToken);
        EnsureCanEdit(admission, actor);

        await ChangeStatusInternalAsync(admission, newStatus, cancellationToken);
        return AdmissionMapper.MapAdmission(admission);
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
            EventRoutingKeys.AdmissionStatusChanged,
            new AdmissionStatusChangedEvent(
                admission.Id,
                admission.ApplicantUserId,
                oldStatus.ToString(),
                newStatus.ToString(),
                DateTime.UtcNow),
            cancellationToken);    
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

    private static void EnsureCanEdit(AdmissionApplication admission, ActorContext actor)
    {
        if (actor.Role is ActorRole.HeadManager or ActorRole.Administrator) return;
        if (actor.Role == ActorRole.Manager && admission.AssignedManagerId == actor.UserId) return;
        throw new ForbiddenException("You can only edit admissions assigned to you");
    }
}
