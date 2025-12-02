namespace BO;

#region BlBoExceptions

[Serializable]
public class BlDoesNotExistException : Exception
{
    public BlDoesNotExistException(string? message) : base(message) { }
    public BlDoesNotExistException(string message, Exception innerException)
        : base(message, innerException) { }
}

[Serializable]
public class BlAlreadyExistsException : Exception
{
    public BlAlreadyExistsException(string? message) : base(message) { }
    public BlAlreadyExistsException(string message, Exception innerException)
        : base(message, innerException) { }
}

[Serializable]
public class BlInvalidEntityException : Exception
{
    public BlInvalidEntityException(string? message) : base(message) { }
    public BlInvalidEntityException(string message, Exception innerException)
        : base(message, innerException) { }
}

[Serializable]
public class BlSendEmailException : Exception
{
    public BlSendEmailException(string? message) : base(message) { }
    public BlSendEmailException(string message, Exception innerException)
        : base(message, innerException) { }
}

[Serializable]
public class BlInvalidActionException : Exception
{
    public BlInvalidActionException(string? message) : base(message) { }
    public BlInvalidActionException(string message, Exception innerException)
        : base(message, innerException) { }
}

#endregion

#region BlInternalExceptions

[Serializable]
public class BlNullPropertyException : Exception
{
    public BlNullPropertyException(string? message) : base(message) { }
    public BlNullPropertyException(string message, Exception innerException)
        : base(message, innerException) { }
}

[Serializable]
public class BlInvalidValueException : Exception
{
    public BlInvalidValueException(string? message) : base(message) { }
    public BlInvalidValueException(string message, Exception innerException)
        : base(message, innerException) { }
}

[Serializable]
public class BlWrongEnumException : Exception
{
    public BlWrongEnumException(string? message) : base(message) { }
    public BlWrongEnumException(string message, Exception innerException)
        : base(message, innerException) { }
}

[Serializable]
internal class BlTemporaryNotAvailableException : Exception
{
    public BlTemporaryNotAvailableException() { }
    public BlTemporaryNotAvailableException(string? message) : base(message) { }
    public BlTemporaryNotAvailableException(string? message, Exception? innerException) : base(message, innerException) { }
}

[Serializable]
public class BlBadAddress : Exception
{
    public BlBadAddress() : base() { }
    public BlBadAddress(string? message) : base(message) { }
    public BlBadAddress(string? message, Exception? innerException) : base(message, innerException) { }
}

#endregion