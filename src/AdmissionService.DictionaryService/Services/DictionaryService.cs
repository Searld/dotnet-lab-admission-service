using AdmissionService.Shared.Events;
using AdmissionService.Shared.Messaging;
using AdmissionService.DictionaryService.Abstractions;
using AdmissionService.DictionaryService.Data;
using AdmissionService.DictionaryService.DTOs;
using AdmissionService.DictionaryService.Entities;
using AdmissionService.DictionaryService.External;
using AdmissionService.DictionaryService.External.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace AdmissionService.DictionaryService.Services;

public class DictionaryService(
    DictionaryServiceDbContext dbContext,
    IExternalDictionaryClient externalClient,
    IMemoryCache cache,
    IMessagePublisher messagePublisher,
    ILogger<DictionaryService> logger)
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
        RunImportAsync("EducationLevels", async () =>
        {
            var levels = await externalClient.GetEducationLevelsAsync();
            await UpsertEducationLevelsAsync(levels);
            return levels.Count;
        });

    public Task<ImportStatusDto> ImportFacultiesAsync() =>
        RunImportAsync("Faculties", async () =>
        {
            var faculties = await externalClient.GetFacultiesAsync();
            await UpsertFacultiesAsync(faculties);
            return faculties.Count;
        });

    public Task<ImportStatusDto> ImportProgramsAsync(int? totalPages = null) =>
        RunImportAsync("Programs", async () =>
        {
            var programModels = await externalClient.GetAllProgramModelsAsync();
            if (programModels.Count == 0)
            {
                return 0;
            }

            await EnsureProgramDependenciesAsync(programModels);
            return await UpsertProgramsAsync(programModels.Select(ExternalDictionaryMapper.ToEntity).ToList());
        });

    public Task<ImportStatusDto> ImportDocumentTypesAsync() =>
        RunImportAsync("DocumentTypes", async () =>
        {
            var models = await externalClient.GetDocumentTypeModelsAsync();
            if (models.Count == 0)
            {
                return 0;
            }

            await EnsureDocumentTypeDependenciesAsync(models);
            return await UpsertDocumentTypesAsync(models);
        });

    public async Task<List<ImportStatusDto>> GetImportStatusesAsync()
    {
        var statuses = await dbContext.ImportStatuses
            .AsNoTracking()
            .OrderByDescending(s => s.StartedAt)
            .ToListAsync();

        return statuses.Select(MapImportStatus).ToList();
    }

    public async Task<ImportStatusDto?> GetLastImportStatusAsync(string importType)
    {
        var status = await dbContext.ImportStatuses
            .AsNoTracking()
            .Where(s => s.ImportType == importType)
            .OrderByDescending(s => s.StartedAt)
            .FirstOrDefaultAsync();

        return status == null ? null : MapImportStatus(status);
    }

    private async Task<ImportStatusDto> RunImportAsync(string importType, Func<Task<int>> importAction)
    {
        logger.LogInformation("Starting import of {ImportType}", importType);

        var importStatus = new ImportStatus { ImportType = importType, Status = ImportState.InProgress };
        dbContext.ImportStatuses.Add(importStatus);
        await dbContext.SaveChangesAsync();

        try
        {
            var importedCount = await importAction();
            importStatus.TotalRecords = importedCount;
            importStatus.ImportedRecords = importedCount;
            importStatus.Status = ImportState.Completed;
            importStatus.CompletedAt = DateTime.UtcNow;

            dbContext.ImportStatuses.Update(importStatus);
            await dbContext.SaveChangesAsync();

            InvalidateCache(importType);

            await messagePublisher.PublishAsync(
                "dictionary.imported",
                new DictionaryImportedEvent(
                    importType,
                    importedCount,
                    importStatus.Status.ToString(),
                    importStatus.CompletedAt.Value),
                CancellationToken.None);

            logger.LogInformation("Successfully imported {Count} records for {ImportType}", importedCount, importType);
            return MapImportStatus(importStatus);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error importing {ImportType}", importType);
            importStatus.Status = ImportState.Failed;
            importStatus.ErrorMessage = ex.Message;
            importStatus.CompletedAt = DateTime.UtcNow;
            dbContext.ImportStatuses.Update(importStatus);
            await dbContext.SaveChangesAsync();
            throw;
        }
    }

    private async Task UpsertEducationLevelsAsync(IReadOnlyCollection<EducationLevel> levels)
    {
        foreach (var level in levels)
        {
            var existing = await dbContext.EducationLevels.FindAsync(level.Id);
            if (existing is null)
            {
                dbContext.EducationLevels.Add(level);
                continue;
            }

            existing.Name = level.Name;
            existing.UpdatedAt = DateTime.UtcNow;
        }

        await dbContext.SaveChangesAsync();
    }

    private async Task UpsertFacultiesAsync(IReadOnlyCollection<Faculty> faculties)
    {
        foreach (var faculty in faculties)
        {
            var existing = await dbContext.Faculties.FindAsync(faculty.Id);
            if (existing is null)
            {
                dbContext.Faculties.Add(faculty);
                continue;
            }

            existing.Name = faculty.Name;
            existing.UpdatedAt = DateTime.UtcNow;
        }

        await dbContext.SaveChangesAsync();
    }

    private async Task EnsureProgramDependenciesAsync(IReadOnlyCollection<ExternalEducationProgramModel> programs)
    {
        var levels = programs
            .Select(p => p.EducationLevel)
            .Where(l => l.Id > 0)
            .GroupBy(l => l.Id)
            .Select(g => ExternalDictionaryMapper.ToEntity(g.First()))
            .ToList();

        var faculties = programs
            .Select(p => p.Faculty)
            .GroupBy(f => f.Id)
            .Select(g => ExternalDictionaryMapper.ToEntity(g.First()))
            .ToList();

        if (levels.Count > 0)
        {
            await UpsertEducationLevelsAsync(levels);
        }

        if (faculties.Count > 0)
        {
            await UpsertFacultiesAsync(faculties);
        }
    }

    private async Task<int> UpsertProgramsAsync(IReadOnlyCollection<EducationProgram> programs)
    {
        var levelIds = await dbContext.EducationLevels.AsNoTracking().Select(l => l.Id).ToListAsync();
        var facultyIds = await dbContext.Faculties.AsNoTracking().Select(f => f.Id).ToListAsync();
        var levelSet = levelIds.ToHashSet();
        var facultySet = facultyIds.ToHashSet();

        var imported = 0;
        var skipped = 0;

        foreach (var program in programs)
        {
            if (!levelSet.Contains(program.EducationLevelId) || !facultySet.Contains(program.FacultyId))
            {
                skipped++;
                logger.LogWarning(
                    "Skip program {ProgramId}: missing faculty {FacultyId} or education level {EducationLevelId}",
                    program.Id,
                    program.FacultyId,
                    program.EducationLevelId);
                continue;
            }

            var existing = await dbContext.Programs.FindAsync(program.Id);
            if (existing is null)
            {
                dbContext.Programs.Add(program);
            }
            else
            {
                existing.Name = program.Name;
                existing.Code = program.Code;
                existing.Language = program.Language;
                existing.EducationForm = program.EducationForm;
                existing.FacultyId = program.FacultyId;
                existing.EducationLevelId = program.EducationLevelId;
                existing.UpdatedAt = DateTime.UtcNow;
            }

            imported++;
        }

        if (imported == 0 && programs.Count > 0)
        {
            throw new InvalidOperationException(
                "Не удалось импортировать программы: отсутствуют связанные факультеты или уровни образования.");
        }

        if (skipped > 0)
        {
            logger.LogWarning("Skipped {Skipped} programs due to missing references", skipped);
        }

        await dbContext.SaveChangesAsync();
        return imported;
    }

    private async Task EnsureDocumentTypeDependenciesAsync(IReadOnlyCollection<ExternalEducationDocumentTypeModel> models)
    {
        var levelModels = models
            .Select(m => m.EducationLevel)
            .Concat(models.SelectMany(m => m.NextEducationLevels ?? []))
            .Where(l => l.Id > 0)
            .GroupBy(l => l.Id)
            .Select(g => g.First())
            .ToList();

        if (levelModels.Count == 0)
        {
            return;
        }

        var levels = levelModels.Select(ExternalDictionaryMapper.ToEntity).ToList();
        await UpsertEducationLevelsAsync(levels);
    }

    private async Task<int> UpsertDocumentTypesAsync(IReadOnlyCollection<ExternalEducationDocumentTypeModel> models)
    {
        var levelSet = (await dbContext.EducationLevels.AsNoTracking()
            .Select(l => l.Id)
            .ToListAsync()).ToHashSet();

        var imported = 0;
        var skipped = 0;

        foreach (var model in models)
        {
            if (!levelSet.Contains(model.EducationLevel.Id))
            {
                skipped++;
                logger.LogWarning(
                    "Skip document type {DocumentTypeId}: missing education level {EducationLevelId}",
                    model.Id,
                    model.EducationLevel.Id);
                continue;
            }

            var entity = await GetOrCreateDocumentTypeAsync(model);
            await AddNextLevelsAsync(entity, model, levelSet);

            imported++;
        }

        if (imported == 0 && models.Count > 0)
        {
            throw new InvalidOperationException(
                "Не удалось импортировать типы документов: отсутствуют связанные уровни образования.");
        }

        if (skipped > 0)
        {
            logger.LogWarning("Skipped {Skipped} document types due to missing education levels", skipped);
        }

        await dbContext.SaveChangesAsync();
        return imported;
    }

    private async Task<EducationDocumentType> GetOrCreateDocumentTypeAsync(ExternalEducationDocumentTypeModel model)
    {
        var entity = await dbContext.EducationDocumentTypes
            .Include(d => d.NextEducationLevels)
            .FirstOrDefaultAsync(d => d.Id == model.Id);

        if (entity is null)
        {
            entity = ExternalDictionaryMapper.ToEntity(model);
            dbContext.EducationDocumentTypes.Add(entity);
        }
        else
        {
            entity.Name = model.Name;
            entity.EducationLevelId = model.EducationLevel.Id;
            entity.UpdatedAt = DateTime.UtcNow;
            entity.NextEducationLevels.Clear();
        }

        return entity;
    }

    private async Task AddNextLevelsAsync(EducationDocumentType entity, ExternalEducationDocumentTypeModel model, HashSet<int> levelSet)
    {
        if (model.NextEducationLevels is null) return;

        foreach (var nextLevel in model.NextEducationLevels)
        {
            if (!levelSet.Contains(nextLevel.Id))
            {
                continue;
            }

            var level = await dbContext.EducationLevels.FindAsync(nextLevel.Id);
            if (level is not null)
            {
                entity.NextEducationLevels.Add(level);
            }
        }
    }

    private void InvalidateCache(string importType)
    {
        cache.Remove("education_levels");
        cache.Remove("faculties");
        cache.Remove("document_types");

        if (importType is "Programs" or "Faculties" or "EducationLevels")
        {
            // Program list cache keys are parameterized; clear the whole cache segment by recreating entries lazily.
            if (cache is MemoryCache memoryCache)
            {
                memoryCache.Compact(1.0);
            }
        }
    }

    private static ImportStatusDto MapImportStatus(ImportStatus status) => new()
    {
        Id = status.Id,
        ImportType = status.ImportType,
        StartedAt = status.StartedAt,
        CompletedAt = status.CompletedAt,
        TotalRecords = status.TotalRecords,
        ImportedRecords = status.ImportedRecords,
        Status = status.Status.ToString(),
        ErrorMessage = status.ErrorMessage
    };
}
