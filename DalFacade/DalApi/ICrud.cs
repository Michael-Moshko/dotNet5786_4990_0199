namespace DalApi;
using DO;

/// <summary>
/// Generic CRUD (Create, Read, Update, Delete) interface for data access operations
/// </summary>
/// <typeparam name="T">The entity type that implements this interface. Must be a reference type.</typeparam>
public interface ICrud<T> where T : class
{
    /// <summary>
    /// Creates a new entity object in the data access layer
    /// </summary>
    /// <param name="item">The entity object to create</param>
    void Create(T item);

    /// <summary>
    /// Retrieves an entity object by its unique identifier
    /// </summary>
    /// <param name="id">The unique identifier of the entity</param>
    /// <returns>The entity object if found; null otherwise</returns>
    T? Read(int id);

    /// <summary>
    /// Retrieves the first entity object that matches the specified filter condition
    /// </summary>
    /// <param name="filter">A predicate to filter the entities</param>
    /// <returns>The first matching entity object if found; null otherwise</returns>
    T? Read(Func<T, bool> filter);

    /// <summary>
    /// Retrieves all entity objects that match an optional filter condition
    /// </summary>
    /// <param name="filter">Optional predicate to filter the entities. If null, returns all entities</param>
    /// <returns>An enumerable collection of matching entity objects</returns>
    IEnumerable<T> ReadAll(Func<T, bool>? filter = null);

    /// <summary>
    /// Updates an existing entity object in the data access layer
    /// </summary>
    /// <param name="item">The entity object with updated values</param>
    void Update(T item);

    /// <summary>
    /// Deletes an entity object by its unique identifier
    /// </summary>
    /// <param name="id">The unique identifier of the entity to delete</param>
    void Delete(int id);

    /// <summary>
    /// Deletes all entity objects from the data access layer
    /// </summary>
    void DeleteAll();
}
