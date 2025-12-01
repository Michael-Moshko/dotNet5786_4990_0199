namespace BO;

/// <summary>
/// Exception thrown when BL tries to access an entity that does not exist in the data layer.
/// This wraps the corresponding DAL exception.
/// </summary>
[Serializable]
public class BlDoesNotExistException : Exception
{
    public BlDoesNotExistException(string? message) : base(message) { }
    public BlDoesNotExistException(string message, Exception innerException)
        : base(message, innerException) { }
}

/// <summary>
/// Exception thrown when BL tries to create an entity that already exists in the data layer.
/// This wraps the corresponding DAL exception.
/// </summary>
[Serializable]
public class BlAlreadyExistsException : Exception
{
    public BlAlreadyExistsException(string? message) : base(message) { }
    public BlAlreadyExistsException(string message, Exception innerException)
        : base(message, innerException) { }
}

/// <summary>
/// Exception thrown when an invalid data operation is attempted in BL.
/// This wraps the corresponding DAL exception.
/// </summary>
[Serializable]
public class BlInvalidDataOperationException : Exception
{
    public BlInvalidDataOperationException(string? message) : base(message) { }
    public BlInvalidDataOperationException(string message, Exception innerException)
        : base(message, innerException) { }
}

/// <summary>
/// Exception thrown when XML file operations fail in the data layer.
/// This wraps the corresponding DAL exception.
/// </summary>
[Serializable]
public class BlXMLFileLoadCreateException : Exception
{
    public BlXMLFileLoadCreateException(string? message) : base(message) { }
    public BlXMLFileLoadCreateException(string message, Exception innerException)
        : base(message, innerException) { }
}

/// <summary>
/// Exception thrown when data format is invalid or cannot be parsed.
/// This wraps the corresponding DAL exception.
/// </summary>
[Serializable]
public class BlFormatException : Exception
{
    public BlFormatException(string? message) : base(message) { }
    public BlFormatException(string message, Exception innerException)
        : base(message, innerException) { }
}

/// <summary>
/// Exception thrown when a required property has a null value in BL operations.
/// </summary>
[Serializable]
public class BlNullPropertyException : Exception
{
    public BlNullPropertyException(string? message) : base(message) { }
}

/// <summary>
/// Exception thrown when an invalid value is provided for a property or parameter.
/// </summary>
[Serializable]
public class BlInvalidValueException : Exception
{
    public BlInvalidValueException(string? message) : base(message) { }
}

/// <summary>
/// Exception thrown when dates are in an incorrect order (e.g., end date before start date).
/// </summary>
[Serializable]
public class BlInvalidDateOrderException : Exception
{
    public BlInvalidDateOrderException(string? message) : base(message) { }
}

/// <summary>
/// Exception thrown when validation of business logic rules fails.
/// </summary>
[Serializable]
public class BlValidationException : Exception
{
    public BlValidationException(string? message) : base(message) { }
}

/// <summary>
/// Exception thrown when an unauthorized operation is attempted.
/// </summary>
[Serializable]
public class BlUnauthorizedAccessException : Exception
{
    public BlUnauthorizedAccessException(string? message) : base(message) { }
}

/// <summary>
/// Exception thrown when an entity cannot be deleted due to business logic constraints.
/// </summary>
[Serializable]
public class BlDeletionNotAllowedException : Exception
{
    public BlDeletionNotAllowedException(string? message) : base(message) { }
}

/// <summary>
/// Exception thrown when an invalid operation is attempted in the business logic layer.
/// </summary>
[Serializable]
public class BlInvalidOperationException : Exception
{
    public BlInvalidOperationException(string? message) : base(message) { }
}

/// <summary>
/// Exception thrown when configuration-related errors occur in the business logic layer.
/// </summary>
[Serializable]
public class BlConfigException : Exception
{
    public BlConfigException(string? message) : base(message) { }
    public BlConfigException(string message, Exception innerException)
        : base(message, innerException) { }
}