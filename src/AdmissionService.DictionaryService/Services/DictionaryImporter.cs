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

public class DictionaryImporter(
    DictionaryServiceDbContext dbContext,
    IExternalDictionaryClient externalClient,
    IMemoryCache cache,
    IMessagePublisher messagePublisher,
    ILogger<DictionaryImporter> logger)
{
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

    private async Task<ImportStatusDto> RunImportAsync(string importType, Func<Task<int>> importAction)
    {
        logger.LogInformation("Starting import of {ImportType}", importType);

        var importStatus = new ImportStatus(importType);
        dbContext.ImportStatuses.Add(importStatus);
        await dbContext.SaveChangesAsync();

        try
        {
            var importedCount = await importAction();
            importStatus.Complete(importedCount);
            dbContext.ImportStatuses.Update(importStatus);
            await dbContext.SaveChangesAsync();

            InvalidateCache(importType);

            await messagePublisher.PublishAsync(
                "dictionary.imported",
                new DictionaryImportedEvent(
                    importType,
                    importedCount,
                    importStatus.Status.ToString(),
                    importStatus.CompletedAt!.Value),
                CancellationToken.None);

            logger.LogInformation("Successfully imported {Count} records for {ImportType}", importedCount, importType);
            return MapImportStatus(importStatus);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error importing {ImportType}", importType);
            importStatus.Fail(ex.Message);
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

            var entity = await CreateOrUpdateDocumentTypeAsync(model);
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

    private async Task<EducationDocumentType> CreateOrUpdateDocumentTypeAsync(ExternalEducationDocumentTypeModel model)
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

    internal static ImportStatusDto MapImportStatus(ImportStatus status) => new()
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
