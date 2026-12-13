namespace AdmissionService.AdmissionService.Exceptions;

public class EntityNotFoundException(string entityName, object? id)
    : Exception($"{entityName} with id {id} not found");

public class ValidationException(string message) : Exception(message);

public class ForbiddenException(string message = "Access denied") : Exception(message);

public class ConflictException(string message) : Exception(message);
