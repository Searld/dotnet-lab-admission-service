namespace AdmissionService.UserService.Exceptions;

public class EntityNotFoundException(string entityName, object? id)
    : Exception($"{entityName} with id {id} not found");

public class EntityAlreadyExistsException(string entityName, string property, object? value)
    : Exception($"{entityName} with {property} '{value}' already exists");

public class ValidationException(string message) : Exception(message);

public class UnauthorizedException(string message = "Unauthorized") : Exception(message);

public class ForbiddenException(string message = "Access denied") : Exception(message);
