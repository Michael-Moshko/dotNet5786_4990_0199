using BlApi;
using Helpers;
using BO;

/// <summary>
/// BL facade implementation for administrative operations.
///
/// This class is the concrete implementation of `BlApi.IAdmin`.
/// It delegates all state-changing operations to `AdminManager` so that:
/// - simulator rules are enforced (Stage7)
/// - observers are notified (Stage5)
/// - DAL clock/config are used consistently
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
