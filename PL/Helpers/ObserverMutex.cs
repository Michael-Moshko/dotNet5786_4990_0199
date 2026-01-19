using System.Threading.Tasks;

namespace PL.Helpers;

/// <summary>
/// Synchronization helper for observer-driven refreshes.
///
/// Problem:
/// BL can fire observers rapidly (clock ticks, list updates, etc.).
/// If each callback triggers an immediate reload, the UI can overlap loads and become sluggish.
///
/// Solution:
/// - Allow only one load at a time.
/// - If another notification arrives while loading, remember "restart requested".
/// - When the current load finishes, optionally rerun once.
/// - Add a small delay to throttle bursts.
///
/// Typical usage pattern:
/// if (mutex.CheckAndSetLoadInProgressOrRestartRequired()) return;
/// Dispatcher.BeginInvoke(async () => {
/// DoLoad();
/// if (await mutex.UnsetLoadInProgressAndCheckRestartRequested()) Observer();
/// });
/// </summary>
internal class ObserverMutex
{
    // Delay added after a load finishes to avoid too many reloads in a short time
    private const int DELAY_MILLISECONDS = 100;

    // Indicates whether a load operation is currently running
    private bool _isLoadInProgress = false;

    // Indicates whether a new load request was received during an active load
    private bool _isRestartRequested = false;

    /// <summary>
    /// Checks whether a load is already in progress.
    /// If so, marks that a restart is required.
    /// Otherwise, marks the load as started.
    /// </summary>
    /// <returns>
    /// True if a load is already in progress (restart required),
    /// False if a new load can start immediately.
    /// </returns>
    internal bool CheckAndSetLoadInProgressOrRestartRequired()
    {
        // We synchronize on this instance; lock scope is tiny (just state update).
        lock (this) // Ensure thread-safe access to shared state
        {
            // If a load is already running, request a restart.
            _isRestartRequested = _isLoadInProgress;

            // Mark load as in progress for the current caller.
            _isLoadInProgress = true;

            // True => caller should exit (another load is active).
            // False => caller may proceed with the load.
            return _isRestartRequested;
        }
    }

    /// <summary>
    /// Marks the current load as finished and checks
    /// whether a restart was requested during the load.
    /// </summary>
    /// <returns>
    /// True if a restart was requested, false otherwise.
    /// </returns>
    internal async Task<bool> UnsetLoadInProgressAndCheckRestartRequested()
    {
        // Small delay to throttle rapid consecutive load requests
        await Task.Delay(DELAY_MILLISECONDS);

        lock (this) // Ensure thread-safe update of shared state
        {
            // Mark the load as completed
            _isLoadInProgress = false;

            // If true, caller should restart the load (exactly once).
            // Note: _isRestartRequested is reset next time CheckAndSet* is called.
            return _isRestartRequested;
        }
    }
}
