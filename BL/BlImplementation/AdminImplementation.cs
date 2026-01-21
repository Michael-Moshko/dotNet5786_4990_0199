using BlApi;
using BO;
using Helpers;

/// <summary>
/// Business Logic implementation for administrative operations.
/// 
/// This class provides the concrete implementation of <see cref="BlApi.IAdmin"/> interface.
/// It serves as a facade that delegates all administrative operations to <see cref="AdminManager"/>,
/// ensuring that:
/// <list type="bullet">
///   <item>Simulator state is validated before state-changing operations (Stage 7)</item>
///   <item>Observer notifications are properly triggered for clock and configuration changes (Stage 5)</item>
///   <item>DAL clock and configuration are accessed consistently through a centralized manager</item>
/// </list>
/// 
/// Key responsibilities:
/// <list type="bullet">
///   <item><b>Database Management:</b> Reset and initialize database through <see cref="ResetDB"/> and <see cref="InitializeDB"/></item>
///   <item><b>Clock Management:</b> Get, advance, and reset the application clock with observer notifications</item>
///   <item><b>Configuration Management:</b> Get and update system configuration with observer notifications</item>
///   <item><b>Observer Pattern:</b> Register/unregister observers for clock and configuration changes</item>
///   <item><b>Simulator Control:</b> Start and stop the background clock simulator (Stage 7)</item>
/// </list>
/// 
/// All write operations are blocked while the simulator is running to prevent race conditions.
/// </summary>
internal class AdminImplementation : IAdmin
{
    private readonly static DalApi.IDal s_dal = DalApi.Factory.Get;

    public void ResetDB()
    {
        // Block writes while simulator is running (Stage7).
        AdminManager.ThrowOnSimulatorIsRunning();

        // Must go through AdminManager so observers (clock/config) are notified.
        AdminManager.ResetDB();
    }

    public void InitializeDB()
    {
        AdminManager.ThrowOnSimulatorIsRunning();

        // Must go through AdminManager so observers (clock/config) are notified.
        AdminManager.InitializeDB();
    }

    /// <summary>
    /// Returns the current application clock (DAL clock; may be simulated).
    /// </summary>
    public DateTime GetClock() => AdminManager.Now;

    public void ForwardClock(TimeUnit unit)
    {
        // Clock changes affect many derived UI values, so we route through AdminManager.UpdateClock.
        AdminManager.ThrowOnSimulatorIsRunning();

        DateTime newClock = unit switch
        {
            TimeUnit.MINUTE => s_dal.Config.Clock.AddMinutes(1),
            TimeUnit.HOUR => s_dal.Config.Clock.AddHours(1),
            TimeUnit.DAY => s_dal.Config.Clock.AddDays(1),
            TimeUnit.MONTH => s_dal.Config.Clock.AddMonths(1),
            TimeUnit.YEAR => s_dal.Config.Clock.AddYears(1),
            _ => s_dal.Config.Clock
        };

        AdminManager.UpdateClock(newClock);
    }

    public void ResetClock()
    {
        AdminManager.ThrowOnSimulatorIsRunning();

        // Set clock to current real time and notify all clock observers.
        AdminManager.UpdateClock(DateTime.Now);
    }

    public BO.Config GetConfig() => AdminManager.GetConfig();

    public void SetConfig(BO.Config configuration)
    {
        AdminManager.ThrowOnSimulatorIsRunning();
        AdminManager.SetConfig(configuration);
    }

    #region Stage5 Observers
    // Expose AdminManager events through public BL API.
    public void AddClockObserver(Action clockObserver) =>
    AdminManager.ClockUpdatedObservers += clockObserver;
    public void RemoveClockObserver(Action clockObserver) =>
    AdminManager.ClockUpdatedObservers -= clockObserver;
    public void AddConfigObserver(Action configObserver) =>
    AdminManager.ConfigUpdatedObservers += configObserver;
    public void RemoveConfigObserver(Action configObserver) =>
    AdminManager.ConfigUpdatedObservers -= configObserver;
    #endregion

    public void StartSimulator(int interval)
    {
        // Simulator start is a state change => block if already running.
        AdminManager.ThrowOnSimulatorIsRunning();
        AdminManager.Start(interval);
    }

    public void StopSimulator()
    {
        // Stop is allowed while running; AdminManager handles thread interruption.
        AdminManager.Stop();
    }
}
