using AdmissionService.AdmissionService.Clients;
using AdmissionService.AdmissionService.Data;
using AdmissionService.AdmissionService.DTOs;
using AdmissionService.AdmissionService.Entities;
using AdmissionService.AdmissionService.Exceptions;
using AdmissionService.Shared;
using Microsoft.EntityFrameworkCore;

namespace AdmissionService.AdmissionService.Services;

public class AdmissionQueries(AdmissionDbContext dbContext, IUserApiClient userApiClient)
{
    public async Task<AdmissionDto> GetAdmissionAsync(
        Guid admissionId,
        ActorContext actor,
        CancellationToken cancellationToken = default)
    {
        var admission = await dbContext.Admissions
            .AsNoTracking()
            .Include(a => a.SelectedPrograms)
            .FirstOrDefaultAsync(a => a.Id == admissionId, cancellationToken)
            ?? throw new EntityNotFoundException("Admission", admissionId);

        EnsureCanView(admission, actor);
        return AdmissionMapper.MapAdmission(admission);
    }

    public async Task<AdmissionDto> GetAdmissionByApplicantUserIdAsync(
        Guid applicantUserId,
        ActorContext actor,
        CancellationToken cancellationToken = default)
    {
        var admission = await dbContext.Admissions
            .Include(a => a.SelectedPrograms)
            .FirstOrDefaultAsync(a => a.ApplicantUserId == applicantUserId, cancellationToken)
            ?? throw new EntityNotFoundException("Admission", applicantUserId);
        EnsureCanView(admission, actor);
        return AdmissionMapper.MapAdmission(admission);
    }

    public async Task<AdmissionPagedListDto> GetAdmissionsAsync(
        ActorContext actor,
        AdmissionListQuery query,
        string? accessToken = null,
        CancellationToken cancellationToken = default)
    {
        if (actor.Role is not (ActorRole.Manager or ActorRole.HeadManager or ActorRole.Administrator))
            throw new ForbiddenException();

        var baseQuery = BuildAdmissionsQuery(actor, query);

        if (string.IsNullOrWhiteSpace(query.NameSearch) || string.IsNullOrEmpty(accessToken))
            return await LoadPageAsync(baseQuery, query, cancellationToken);

        return await SearchByProfileAsync(baseQuery, query, accessToken, cancellationToken);
    }

    private static async Task<AdmissionPagedListDto> LoadPageAsync(
        IQueryable<AdmissionApplication> baseQuery, AdmissionListQuery query, CancellationToken cancellationToken)
    {
        var total = await baseQuery.CountAsync(cancellationToken);
        var items = await baseQuery
            .Skip((query.Page - 1) * query.Size)
            .Take(query.Size)
            .ToListAsync(cancellationToken);

        return BuildPage(query, items.Select(AdmissionMapper.MapListItem).ToList(), total);
    }

    private async Task<AdmissionPagedListDto> SearchByProfileAsync(
        IQueryable<AdmissionApplication> baseQuery, AdmissionListQuery query,
        string accessToken, CancellationToken cancellationToken)
    {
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
            .Select(AdmissionMapper.MapListItem)
            .ToList();

        return BuildPage(query, pagedItems, filtered.Count);
    }

    private static AdmissionPagedListDto BuildPage(
        AdmissionListQuery query, List<AdmissionListItemDto> items, int total) => new()
    {
        Items = items,
        Pagination = new PageInfoDto { Current = query.Page, Size = query.Size, Count = total }
    };

    private IQueryable<AdmissionApplication> BuildAdmissionsQuery(ActorContext actor, AdmissionListQuery query)
    {
        var q = dbContext.Admissions
            .AsNoTracking()
            .Include(a => a.SelectedPrograms)
            .AsQueryable();

        if (query.Status is not null && Enum.TryParse<AdmissionStatus>(query.Status, out var status))
            q = q.Where(a => a.Status == status);

        if (query.UnassignedOnly == true)
            q = q.Where(a => a.AssignedManagerId == null);

        if (query.AssignedToMeOnly == true && actor.Role == ActorRole.Manager)
            q = q.Where(a => a.AssignedManagerId == actor.UserId);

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

    private static void EnsureCanView(AdmissionApplication admission, ActorContext actor)
    {
        if (actor.Role is ActorRole.Manager or ActorRole.HeadManager or ActorRole.Administrator) return;
        if (actor.Role == ActorRole.Applicant && admission.ApplicantUserId == actor.UserId) return;
        throw new ForbiddenException();
    }
}
