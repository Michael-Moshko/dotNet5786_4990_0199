namespace BO;

#region BlBoExceptions

/// <summary>
/// Exception thrown when a requested entity does not exist in the business logic layer.
/// </summary>
[Serializable]
public class BlDoesNotExistException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BlDoesNotExistException"/> class with a specified error message.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    public BlDoesNotExistException(string? message) : base(message) { }
    
    /// <summary>
    /// Initializes a new instance of the <see cref="BlDoesNotExistException"/> class with a specified error message and a reference to the inner exception.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    /// <param name="innerException">The exception that is the cause of the current exception.</param>
    public BlDoesNotExistException(string message, Exception innerException)
        : base(message, innerException) { }
}

/// <summary>
/// Exception thrown when an operation is attempted with invalid performance settings or state while the simulator is running.
/// </summary>
[Serializable]
public class BlInvalidPerformanceWhileSimulatorRunningException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BlInvalidPerformanceWhileSimulatorRunningException"/> class with a specified error message.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    public BlInvalidPerformanceWhileSimulatorRunningException(string? message) : base(message) { }

    /// <summary>
    /// Initializes a new instance of the <see cref="BlInvalidPerformanceWhileSimulatorRunningException"/> class with a specified error message
    /// and a reference to the inner exception.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    /// <param name="innerException">The exception that is the cause of the current exception.</param>
    public BlInvalidPerformanceWhileSimulatorRunningException(string message, Exception innerException)
        : base(message, innerException) { }
}

/// <summary>
/// Exception thrown when attempting to create an entity that already exists in the business logic layer.
/// </summary>
[Serializable]
public class BlAlreadyExistsException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BlAlreadyExistsException"/> class with a specified error message.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    public BlAlreadyExistsException(string? message) : base(message) { }
    
    /// <summary>
    /// Initializes a new instance of the <see cref="BlAlreadyExistsException"/> class with a specified error message and a reference to the inner exception.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    /// <param name="innerException">The exception that is the cause of the current exception.</param>
    public BlAlreadyExistsException(string message, Exception innerException)
        : base(message, innerException) { }
}

/// <summary>
/// Exception thrown when an entity has invalid data or violates business rules.
/// </summary>
[Serializable]
public class BlInvalidEntityException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BlInvalidEntityException"/> class with a specified error message.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    public BlInvalidEntityException(string? message) : base(message) { }
    
    /// <summary>
    /// Initializes a new instance of the <see cref="BlInvalidEntityException"/> class with a specified error message and a reference to the inner exception.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    /// <param name="innerException">The exception that is the cause of the current exception.</param>
    public BlInvalidEntityException(string message, Exception innerException)
        : base(message, innerException) { }
}

/// <summary>
/// Exception thrown when an email sending operation fails in the business logic layer.
/// </summary>
[Serializable]
public class BlSendEmailException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BlSendEmailException"/> class with a specified error message.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    public BlSendEmailException(string? message) : base(message) { }
    
    /// <summary>
    /// Initializes a new instance of the <see cref="BlSendEmailException"/> class with a specified error message and a reference to the inner exception.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    /// <param name="innerException">The exception that is the cause of the current exception.</param>
    public BlSendEmailException(string message, Exception innerException)
        : base(message, innerException) { }
}

/// <summary>
/// Exception thrown when an invalid or unauthorized action is attempted in the business logic layer.
/// </summary>
[Serializable]
public class BlInvalidActionException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BlInvalidActionException"/> class with a specified error message.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    public BlInvalidActionException(string? message) : base(message) { }
    
    /// <summary>
    /// Initializes a new instance of the <see cref="BlInvalidActionException"/> class with a specified error message and a reference to the inner exception.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    /// <param name="innerException">The exception that is the cause of the current exception.</param>
    public BlInvalidActionException(string message, Exception innerException)
        : base(message, innerException) { }
}

#endregion

#region BlInternalExceptions

/// <summary>
/// Exception thrown when a required property is null in the business logic layer.
/// </summary>
[Serializable]
public class BlNullPropertyException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BlNullPropertyException"/> class with a specified error message.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    public BlNullPropertyException(string? message) : base(message) { }
    
    /// <summary>
    /// Initializes a new instance of the <see cref="BlNullPropertyException"/> class with a specified error message and a reference to the inner exception.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    /// <param name="innerException">The exception that is the cause of the current exception.</param>
    public BlNullPropertyException(string message, Exception innerException)
        : base(message, innerException) { }
}

/// <summary>
/// Exception thrown when a property or parameter has an invalid value in the business logic layer.
/// </summary>
[Serializable]
public class BlInvalidValueException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BlInvalidValueException"/> class with a specified error message.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    public BlInvalidValueException(string? message) : base(message) { }
    
    /// <summary>
    /// Initializes a new instance of the <see cref="BlInvalidValueException"/> class with a specified error message and a reference to the inner exception.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    /// <param name="innerException">The exception that is the cause of the current exception.</param>
    public BlInvalidValueException(string message, Exception innerException)
        : base(message, innerException) { }
}

/// <summary>
/// Exception thrown when an invalid or unexpected enum value is encountered in the business logic layer.
/// </summary>
[Serializable]
public class BlWrongEnumException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BlWrongEnumException"/> class with a specified error message.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    public BlWrongEnumException(string? message) : base(message) { }
    
    /// <summary>
    /// Initializes a new instance of the <see cref="BlWrongEnumException"/> class with a specified error message and a reference to the inner exception.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    /// <param name="innerException">The exception that is the cause of the current exception.</param>
    public BlWrongEnumException(string message, Exception innerException)
        : base(message, innerException) { }
}

/// <summary>
/// Internal exception thrown when a feature or service is temporarily unavailable.
/// </summary>
[Serializable]
internal class BlTemporaryNotAvailableException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BlTemporaryNotAvailableException"/> class.
    /// </summary>
    public BlTemporaryNotAvailableException() { }
    
    /// <summary>
    /// Initializes a new instance of the <see cref="BlTemporaryNotAvailableException"/> class with a specified error message.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    public BlTemporaryNotAvailableException(string? message) : base(message) { }
    
    /// <summary>
    /// Initializes a new instance of the <see cref="BlTemporaryNotAvailableException"/> class with a specified error message and a reference to the inner exception.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    /// <param name="innerException">The exception that is the cause of the current exception.</param>
    public BlTemporaryNotAvailableException(string? message, Exception? innerException) : base(message, innerException) { }
}

/// <summary>
/// Exception thrown when an address is invalid or malformed in the business logic layer.
/// </summary>
[Serializable]
public class BlBadAddress : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BlBadAddress"/> class.
    /// </summary>
    public BlBadAddress() : base() { }
    
    /// <summary>
    /// Initializes a new instance of the <see cref="BlBadAddress"/> class with a specified error message.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    public BlBadAddress(string? message) : base(message) { }
    
    /// <summary>
    /// Initializes a new instance of the <see cref="BlBadAddress"/> class with a specified error message and a reference to the inner exception.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    /// <param name="innerException">The exception that is the cause of the current exception.</param>
    public BlBadAddress(string? message, Exception? innerException) : base(message, innerException) { }
}

#endregion