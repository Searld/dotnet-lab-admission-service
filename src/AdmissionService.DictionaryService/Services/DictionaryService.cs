using AdmissionService.DictionaryService.Abstractions;
using AdmissionService.DictionaryService.Data;
using AdmissionService.DictionaryService.DTOs;
using AdmissionService.DictionaryService.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace AdmissionService.DictionaryService.Services;

public class DictionaryService(
    DictionaryServiceDbContext dbContext,
    IMemoryCache cache,
    DictionaryImporter importer)
    : IDictionaryService
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(5);

    public async Task<List<EducationLevelDto>> GetEducationLevelsAsync()
    {
        return await cache.GetOrCreateAsync("education_levels", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheDuration;
            return await dbContext.EducationLevels
                .AsNoTracking()
                .OrderBy(l => l.Name)
                .Select(l => new EducationLevelDto { Id = l.Id, Name = l.Name })
                .ToListAsync();
        }) ?? [];
    }

    public async Task<List<FacultyDto>> GetFacultiesAsync()
    {
        return await cache.GetOrCreateAsync("faculties", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheDuration;
            return await dbContext.Faculties
                .AsNoTracking()
                .OrderBy(f => f.Name)
                .Select(f => new FacultyDto { Id = f.Id, Name = f.Name, CreatedAt = f.CreatedAt })
                .ToListAsync();
        }) ?? [];
    }

    public async Task<ProgramPagedListDto> GetProgramsAsync(ProgramQuery options)
    {
        var cacheKey =
            $"programs:{options.Page}:{options.Size}:{options.FacultyId}:{options.EducationLevelId}:{options.EducationForm}:{options.Language}:{options.Search}";

        if (cache.TryGetValue(cacheKey, out ProgramPagedListDto? cached) && cached is not null)
        {
            return cached;
        }

        var query = FilterPrograms(options);
        var result = await LoadProgramPageAsync(query, options);
        cache.Set(cacheKey, result, CacheDuration);
        return result;
    }

    private IQueryable<EducationProgram> FilterPrograms(ProgramQuery options)
    {
        var query = dbContext.Programs.AsNoTracking().AsQueryable();

        if (options.FacultyId.HasValue)
        {
            query = query.Where(p => p.FacultyId == options.FacultyId.Value);
        }

        if (options.EducationLevelId.HasValue)
        {
            query = query.Where(p => p.EducationLevelId == options.EducationLevelId.Value);
        }

        if (!string.IsNullOrWhiteSpace(options.EducationForm))
        {
            query = query.Where(p => p.EducationForm == options.EducationForm);
        }

        if (!string.IsNullOrWhiteSpace(options.Language))
        {
            query = query.Where(p => p.Language == options.Language);
        }

        if (!string.IsNullOrWhiteSpace(options.Search))
        {
            var term = options.Search.Trim().ToLowerInvariant();
            query = query.Where(p =>
                p.Name.ToLower().Contains(term) ||
                (p.Code != null && p.Code.ToLower().Contains(term)));
        }

        return query;
    }

    private static async Task<ProgramPagedListDto> LoadProgramPageAsync(
        IQueryable<EducationProgram> query, ProgramQuery options)
    {
        var totalCount = await query.CountAsync();

        var programs = await query
            .Include(p => p.Faculty)
            .Include(p => p.EducationLevel)
            .OrderBy(p => p.Name)
            .Skip((options.Page - 1) * options.Size)
            .Take(options.Size)
            .Select(p => new ProgramDto
            {
                Id = p.Id,
                Name = p.Name,
                Code = p.Code,
                Language = p.Language,
                EducationForm = p.EducationForm,
                Faculty = p.Faculty == null
                    ? null
                    : new FacultyDto { Id = p.Faculty.Id, Name = p.Faculty.Name, CreatedAt = p.Faculty.CreatedAt },
                EducationLevel = p.EducationLevel == null
                    ? null
                    : new EducationLevelDto { Id = p.EducationLevel.Id, Name = p.EducationLevel.Name },
                CreatedAt = p.CreatedAt
            })
            .ToListAsync();

        return new ProgramPagedListDto
        {
            Programs = programs,
            Pagination = new PageInfoDto { Current = options.Page, Size = options.Size, Count = totalCount }
        };
    }

    public async Task<ProgramDto?> GetProgramByIdAsync(Guid programId)
    {
        var program = await dbContext.Programs
            .AsNoTracking()
            .Include(p => p.Faculty)
            .Include(p => p.EducationLevel)
            .FirstOrDefaultAsync(p => p.Id == programId);

        if (program is null) return null;

        return new ProgramDto
        {
            Id = program.Id,
            Name = program.Name,
            Code = program.Code,
            Language = program.Language,
            EducationForm = program.EducationForm,
            Faculty = program.Faculty == null
                ? null
                : new FacultyDto { Id = program.Faculty.Id, Name = program.Faculty.Name, CreatedAt = program.Faculty.CreatedAt },
            EducationLevel = program.EducationLevel == null
                ? null
                : new EducationLevelDto { Id = program.EducationLevel.Id, Name = program.EducationLevel.Name },
            CreatedAt = program.CreatedAt
        };
    }

    public async Task<List<EducationDocumentTypeDto>> GetDocumentTypesAsync()
    {
        return await cache.GetOrCreateAsync("document_types", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheDuration;
            return await dbContext.EducationDocumentTypes
                .AsNoTracking()
                .Include(dt => dt.EducationLevel)
                .Include(dt => dt.NextEducationLevels)
                .OrderBy(dt => dt.Name)
                .Select(dt => new EducationDocumentTypeDto
                {
                    Id = dt.Id,
                    Name = dt.Name,
                    EducationLevel = dt.EducationLevel == null
                        ? null
                        : new EducationLevelDto { Id = dt.EducationLevel.Id, Name = dt.EducationLevel.Name },
                    NextEducationLevels = dt.NextEducationLevels
                        .Select(l => new EducationLevelDto { Id = l.Id, Name = l.Name })
                        .ToList(),
                    CreatedAt = dt.CreatedAt
                })
                .ToListAsync();
        }) ?? [];
    }

    public Task<ImportStatusDto> ImportEducationLevelsAsync() =>
        importer.ImportEducationLevelsAsync();

    public Task<ImportStatusDto> ImportFacultiesAsync() =>
        importer.ImportFacultiesAsync();

    public Task<ImportStatusDto> ImportProgramsAsync(int? totalPages = null) =>
        importer.ImportProgramsAsync(totalPages);

    public Task<ImportStatusDto> ImportDocumentTypesAsync() =>
        importer.ImportDocumentTypesAsync();

    public async Task<List<ImportStatusDto>> GetImportStatusesAsync()
    {
        var statuses = await dbContext.ImportStatuses
            .AsNoTracking()
            .OrderByDescending(s => s.StartedAt)
            .ToListAsync();

        return statuses.Select(DictionaryImporter.MapImportStatus).ToList();
    }

    public async Task<ImportStatusDto?> GetLastImportStatusAsync(string importType)
    {
        var status = await dbContext.ImportStatuses
            .AsNoTracking()
            .Where(s => s.ImportType == importType)
            .OrderByDescending(s => s.StartedAt)
            .FirstOrDefaultAsync();

        return status == null ? null : DictionaryImporter.MapImportStatus(status);
    }
}
