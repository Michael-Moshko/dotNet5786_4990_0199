namespace DO;

/// <summary>
/// DAL-layer exceptions.
///
/// These exceptions are thrown by DAL implementations (List/XML/etc.) and typically wrapped by BL
/// into user-facing `BO.*` exceptions.
/// </summary>

/// <summary>
/// Thrown when an entity is not found in the data source.
/// </summary>
public class DalDoesNotFoundException(string? message) : Exception(message) { }

/// <summary>
/// Thrown when attempting to create an entity that already exists.
/// </summary>
public class DalAlreadyExistsException(string? message) : Exception(message) { }

/// <summary>
/// Thrown when an invalid data operation is attempted (e.g., illegal state changes or invalid IDs).
/// </summary>
public class DalInvalidDataOperationException(string? message) : Exception(message) { }

/// <summary>
/// Thrown when an XML file cannot be created or loaded by XML DAL.
/// </summary>
public class DalXMLFileLoadCreateException(string? message) : Exception(message) { }

/// <summary>
/// Thrown when data format is invalid or cannot be parsed.
/// </summary>
public class FormatExceptions(string? message) : Exception(message) { }
