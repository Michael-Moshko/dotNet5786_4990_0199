namespace BO;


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
public class BlXmlFileLoadCreateException : Exception
{
    public BlXmlFileLoadCreateException(string? message) : base(message) { }

    public BlXmlFileLoadCreateException(string message, Exception innerException)
        : base(message, innerException) { }
}

/// <summary>
/// עטיפה לחריגות DAL שקשורות לתצורה (Config) אם יש כאלה.
/// </summary>
[Serializable]
public class BlConfigException : Exception
{
    public BlConfigException(string? message) : base(message) { }

    public BlConfigException(string message, Exception innerException)
        : base(message, innerException) { }
}


[Serializable]
public class BlNullPropertyException : Exception
{
    public BlNullPropertyException(string? message) : base(message) { }

    public BlNullPropertyException(string message, Exception innerException)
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
public class BlInvalidFormatException : Exception
{
    public BlInvalidFormatException(string? message) : base(message) { }

    public BlInvalidFormatException(string message, Exception innerException)
        : base(message, innerException) { }
}

[Serializable]
public class BLBadAddress : Exception
{
    public BLBadAddress() : base() { }

    public BLBadAddress(string? message) : base(message) { }

    public BLBadAddress(string message, Exception innerException)
        : base(message, innerException) { }
}

[Serializable]
public class BLTemporaryNotAvailableException : Exception
{
    public BLTemporaryNotAvailableException() : base() { }

    public BLTemporaryNotAvailableException(string? message) : base(message) { }

    public BLTemporaryNotAvailableException(string message, Exception innerException)
        : base(message, innerException) { }
}
