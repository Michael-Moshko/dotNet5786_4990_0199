using Helpers;
namespace Helpers;

/// <summary>
/// Observer infrastructure for BL entities.
///
/// Supports two observation scopes:
/// - List observers: update list screens when any change may affect list presentation.
/// - Item observers: update a single entity screen (keyed by entity ID).
///
/// Notes:
/// - Uses delegates/events; PL must unsubscribe to avoid memory leaks.
/// - Item observers are stored only for IDs that actually have subscribers.
/// </summary>
class ObserverManager //stage5
{
    // List-level observers (e.g., list windows).
    private event Action? _listObservers;

    // Item-level observers keyed by entity ID.
    // The value is a multicast delegate (may contain multiple subscribers).
    private readonly Dictionary<int, Action?> _specificObservers = new();

    internal void AddListObserver(Action observer) => _listObservers += observer;
    internal void RemoveListObserver(Action observer) => _listObservers -= observer;

    internal void AddObserver(int id, Action observer)
    {
        // If there are already observers for this ID, add to the multicast delegate.
        if (_specificObservers.ContainsKey(id))
            _specificObservers[id] += observer;
        else
            _specificObservers[id] = observer;
    }

    internal void RemoveObserver(int id, Action observer)
    {
        // Remove observer from the multicast delegate.
        // If no delegates remain, remove the dictionary entry to keep memory usage low.
        if (_specificObservers.ContainsKey(id) && _specificObservers[id] is not null)
        {
            Action? specificObserver = _specificObservers[id];
            specificObserver -= observer;
            if (specificObserver?.GetInvocationList().Length == 0)
                _specificObservers.Remove(id);
        }
    }

    /// <summary>
    /// Notify all list observers (used when any change could affect list content or ordering).
    /// </summary>
    internal void NotifyListUpdated() => _listObservers?.Invoke();

    /// <summary>
    /// Notify observers for a specific entity ID (used to refresh details windows).
    /// </summary>
    internal void NotifyItemUpdated(int id)
    {
        if (_specificObservers.ContainsKey(id))
            _specificObservers[id]?.Invoke();
    }
}
