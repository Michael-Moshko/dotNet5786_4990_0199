namespace BlApi;

/// <summary>
/// Observer registration contract (Stage5).
///
/// Allows Presentation Layer to subscribe to:
/// - list changes (any change affecting list presentation)
/// - a specific entity instance (keyed by entity ID)
///
/// Important: PL must unsubscribe (remove) observers when windows close to avoid memory leaks.
/// </summary>
public interface IObservable //stage5
{
    /// <summary>
    /// Register observer for changes in a list of entities.
    /// </summary>
    /// <param name="listObserver">Observer callback to register.</param>
    void AddObserver(Action listObserver);

    /// <summary>
    /// Register observer for changes in a specific entity instance.
    /// </summary>
    /// <param name="id">Identifier of the entity instance to observe.</param>
    /// <param name="observer">Observer callback to register.</param>
    void AddObserver(int id, Action observer);

    /// <summary>
    /// Unregister observer for changes in a list of entities.
    /// </summary>
    /// <param name="listObserver">Observer callback to unregister.</param>
    void RemoveObserver(Action listObserver);

    /// <summary>
    /// Unregister observer for changes in a specific entity instance.
    /// </summary>
    /// <param name="id">Identifier of the entity instance that was observed.</param>
    /// <param name="observer">Observer callback to unregister.</param>
    void RemoveObserver(int id, Action observer);
}
