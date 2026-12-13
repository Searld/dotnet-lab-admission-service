namespace AdmissionService.Shared.Events;

public record DictionaryImportedEvent(
    string ImportType,
    int ImportedRecords,
    string Status,
    DateTime CompletedAt);
