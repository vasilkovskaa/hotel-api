namespace Hotel.Api.Errors;

public class NotFoundException(string entityName, object key)
    : Exception($"{entityName} з id {key} не знайдено");

public class ConflictException(string message) : Exception(message);

public class BusinessRuleException(string message) : Exception(message);