namespace AdmissionService.FileService.Exceptions;

public class EntityNotFoundException(string entity, object? id)
    : Exception($"{entity} with id {id} not found");

public class ValidationException(string message) : Exception(message);

public class ForbiddenException(string message = "Access denied") : Exception(message);
