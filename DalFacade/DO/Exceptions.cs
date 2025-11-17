namespace DO;

    /// <summary>
    /// Exception thrown when an entity is not found in the data source.
    /// </summary>
    public class DalDoesNotFoundException (string? message): Exception(message) { }

    /// <summary>
    /// Exception thrown when an entity already exists in the data source.
    /// </summary>
    public class DalAlreadyExistsException (string? message): Exception(message) { }

    /// <summary>
    /// Exception thrown when an invalid data operation is attempted.
    /// </summary>
    public class DalInvalidDataOperationException (string? message): Exception(message){ }

    public class DalXMLFileLoadCreateException (string? message): Exception(message) { }


    /// <summary>
    /// Exception thrown when data format is invalid or cannot be parsed.
    /// </summary>
    public class FormatExceptions (string? message): Exception(message) { }
