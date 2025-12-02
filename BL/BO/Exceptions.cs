using System;

namespace BO;

    /// <summary>
    /// Base type for all BL exceptions.
    /// </summary>
    [Serializable]
    public class BlException : Exception
    {
        public BlException() { }
        public BlException(string? message) : base(message) { }
        public BlException(string message, Exception innerException) : base(message, innerException) { }
    }

    // ================================================================
    // External / DAL-Wrapping Exceptions
    // ================================================================

    [Serializable]
    public class BlDoesNotExistException : BlException
    {
        public BlDoesNotExistException(string? message) : base(message) { }
        public BlDoesNotExistException(string message, Exception innerException)
            : base(message, innerException) { }
    }

    [Serializable]
    public class BlAlreadyExistsException : BlException
    {
        public BlAlreadyExistsException(string? message) : base(message) { }
        public BlAlreadyExistsException(string message, Exception innerException)
            : base(message, innerException) { }
    }

    /// <summary>
    /// Wraps DAL XML load/create exceptions.
    /// </summary>
    [Serializable]
    public class BlXmlFileLoadCreateException : BlException
    {
        public BlXmlFileLoadCreateException(string? message) : base(message) { }
        public BlXmlFileLoadCreateException(string message, Exception innerException)
            : base(message, innerException) { }
    }

    /// <summary>
    /// Errors related to configuration (wrong ranges, negative values, etc.)
    /// </summary>
    [Serializable]
    public class BlConfigException : BlException
    {
        public BlConfigException(string? message) : base(message) { }
        public BlConfigException(string message, Exception innerException)
            : base(message, innerException) { }
    }

    // ================================================================
    // Internal BL Validation Exceptions
    // ================================================================

    [Serializable]
    public class BlNullPropertyException : BlException
    {
        public BlNullPropertyException(string? message) : base(message) { }
        public BlNullPropertyException(string message, Exception innerException)
            : base(message, innerException) { }
    }

    [Serializable]
    public class BlWrongEnumException : BlException
    {
        public BlWrongEnumException(string? message) : base(message) { }
        public BlWrongEnumException(string message, Exception innerException)
            : base(message, innerException) { }
    }

    [Serializable]
    public class BlInvalidFormatException : BlException
    {
        public BlInvalidFormatException(string? message) : base(message) { }
        public BlInvalidFormatException(string message, Exception innerException)
            : base(message, innerException) { }
    }

    /// <summary>
    /// Bad or unresolved address (used for geocoding failures).
    /// </summary>
    [Serializable]
    public class BlBadAddressException : BlException
    {
        public BlBadAddressException() { }
        public BlBadAddressException(string? message) : base(message) { }
        public BlBadAddressException(string message, Exception innerException)
            : base(message, innerException) { }
    }

    [Serializable]
    public class BlTemporaryNotAvailableException : BlException
    {
        public BlTemporaryNotAvailableException() { }
        public BlTemporaryNotAvailableException(string? message) : base(message) { }
        public BlTemporaryNotAvailableException(string message, Exception innerException)
            : base(message, innerException) { }
    }

    /// <summary>
    /// Logical operation not allowed (delete courier with deliveries, close order twice, etc.)
    /// </summary>
    [Serializable]
    public class BlInvalidActionException : BlException
    {
        public BlInvalidActionException(string? message) : base(message) { }
        public BlInvalidActionException(string message, Exception innerException)
            : base(message, innerException) { }
    }