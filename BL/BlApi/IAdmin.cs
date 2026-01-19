namespace BlApi;

public interface IAdmin
{
    /// <summary>
    /// Resets the underlying database/storage to an empty state.
    /// Implementations should notify observers (clock/config) after reset.
    /// </summary>
    void ResetDB(); //stage 4

    /// <summary>
    /// Initializes the underlying database/storage with sample data.
    /// Implementations should notify observers (clock/config) after init.
    /// </summary>
    void InitializeDB(); //stage 4

    /// <summary>
    /// Gets the current application clock value.
    /// Note: this is the DAL clock and may be simulated.
    /// </summary>
    DateTime GetClock(); //stage 4

    /// <summary>
    /// Advances the application clock by one unit and notifies observers.
    /// </summary>
    void ForwardClock(BO.TimeUnit unit); //stage 4

    /// <summary>
    /// Sets system clock to current real time (DateTime.Now) and notifies clock observers.
    /// </summary>
    void ResetClock();

    /// <summary>
    /// Gets current system configuration snapshot.
    /// </summary>
    BO.Config GetConfig(); //stage 4

    /// <summary>
    /// Updates configuration values.
    /// Should notify configuration observers when values change.
    /// </summary>
    void SetConfig(BO.Config configuration); //stage 4

    #region Stage 5
    /// <summary>Registers an observer called when configuration changes.</summary>
    void AddConfigObserver(Action configObserver);
    /// <summary>Unregisters a configuration observer.</summary>
    void RemoveConfigObserver(Action configObserver);
    /// <summary>Registers an observer called when the clock changes.</summary>
    void AddClockObserver(Action clockObserver);
    /// <summary>Unregisters a clock observer.</summary>
    void RemoveClockObserver(Action clockObserver);
    #endregion Stage 5

    /// <summary>
    /// Starts the simulator (Stage 7): advances clock periodically in the background.
    /// </summary>
    void StartSimulator(int interval); //stage 7

    /// <summary>
    /// Stops the simulator (Stage 7).
    /// </summary>
    void StopSimulator(); //stage 7
}
