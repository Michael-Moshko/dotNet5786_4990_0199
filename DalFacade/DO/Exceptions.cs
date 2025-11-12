namespace DO;

    /// <summary>
    /// Exception thrown when an entity is not found in the data source.
    /// </summary>
    public class DalDoesNotFoundException : Exception
    {
        public DalDoesNotFoundException(string? message) : base(message) { }
    }
    /// <summary>
    /// Exception thrown when an entity already exists in the data source.
    /// </summary>
    public class DalAlreadyExistsException : Exception
    {
        public DalAlreadyExistsException(string? message) : base(message) { }
    }
    
    /// <summary>
    /// Exception thrown when an invalid data operation is attempted.
    /// </summary>
    public class DalInvalidDataOperationException : Exception
    {
        public DalInvalidDataOperationException(string? message) : base(message) { }
    }
    public class DalXMLFileLoadCreateException : Exception
    {
        public DalXMLFileLoadCreateException(string? message) : base(message) { }
    }
