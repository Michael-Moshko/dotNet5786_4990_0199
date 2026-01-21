//using BO;
using System.Runtime.CompilerServices;

namespace Helpers;

/// <summary>
/// Internal BL manager for application-wide configuration and clock policies.
//
/// Responsibilities:
/// - Exposes the application clock (`Now`) which is stored in DAL config (may be simulated)
/// - Reads/writes configuration values (manager credentials, company location, speed/range parameters)
/// - Raises observer events so PL can refresh UI without polling (Stage5)
/// - Hosts the simulator thread that periodically advances the clock (Stage7)
///
/// Concurrency:
/// - `BlMutex` protects DAL operations that must not overlap with simulator ticks.
/// - Some operations additionally use MethodImplOptions.Synchronized for simplicity.
/// </summary>
internal static class AdminManager //stage4
{
    #region Stage4-7
    private static readonly DalApi.IDal s_dal = DalApi.Factory.Get; //stage4

    /// <summary>
    /// Current system time used throughout the application.
    /// IMPORTANT: this is the DAL clock, which can be simulated (not DateTime.Now).
    /// </summary>
    internal static DateTime Now { get => s_dal.Config.Clock; } //stage4

    // Stage5 observer events: PL subscribes to these to refresh live UI.
    internal static event Action? ConfigUpdatedObservers; //stage5
    internal static event Action? ClockUpdatedObservers; //stage5

    // Placeholder for periodic tasks that may be scheduled on clock updates (Stage7).
    // (Kept for stage structure/backward compatibility.)
    private static Task? _periodicTask = null; //stage7

    /// <summary>
    /// Updates the application's clock.
    ///
    /// Side effects:
    /// - Kicks periodic jobs (e.g., auto-deactivate inactive couriers)
    /// - Notifies order list observers so time-based fields refresh (TimeLeft, ScheduleStatus, etc.)
    /// - Notifies clock observers (PL labels, dashboards)
    ///
    /// Note: this method does not take the global mutex; callers advancing clock from simulator already
    /// serialize via the simulator loop and BL layers use `BlMutex` on state-changing operations.
    /// </summary>
    /// <param name="newClock">New clock value to set in DAL.</param>
    internal static void UpdateClock(DateTime newClock) //stage4-7
    {
        var oldClock = s_dal.Config.Clock; //stage4 (kept for potential future logic)
        s_dal.Config.Clock = newClock; //stage4

        // Periodic/time-based business rule updates:
        // Run off-thread to avoid blocking the simulator tick / UI thread.
        _ = Task.Run(() => CourierManager.DeactivateInactiveCouriers());

        // Orders include time-based derived fields; notify list observers on every clock change.
        OrderManager.Observers.NotifyListUpdated();

        // Notify all UI observers that the clock changed.
        ClockUpdatedObservers?.Invoke();
    }

    /// <summary>
    /// Returns a snapshot of current configuration values.
    /// The method is synchronized to keep a consistent view while simulator may update values.
    /// </summary>
    [MethodImpl(MethodImplOptions.Synchronized)] //stage7
    internal static BO.Config GetConfig() //stage4
    => new BO.Config()
    {
        ManagerId = s_dal.Config.ManagerId,
        ManagerPassword = s_dal.Config.ManagerPassword,
        CompanyAddress = s_dal.Config.CompanyAddress,
        MaxAirDistanceKm = s_dal.Config.MaxAirDistanceKm,

        CarAverageSpeedKmh = s_dal.Config.CarAverageSpeedKmh,
        MotorcycleAverageSpeedKmh = s_dal.Config.MotorcycleAverageSpeedKmh,
        BicycleAverageSpeedKmh = s_dal.Config.BicycleAverageSpeedKmh,
        TruckAverageSpeedKmh = s_dal.Config.TruckAverageSpeedKmh,

        MaxSupplyRange = s_dal.Config.MaxSupplyRange,
        RiskRange = s_dal.Config.RiskRange,
        InactivityRange = s_dal.Config.InactivityRange
    };

    /// <summary>
    /// Updates configuration values in DAL.
    /// Only raises observer notifications if a value actually changed.
    /// </summary>
    [MethodImpl(MethodImplOptions.Synchronized)] //stage7
    internal static void SetConfig(BO.Config configuration) //stage4
    {
        // Validate manager-provided config BEFORE applying it.
        // This does not change the existing persistence logic; it only prevents invalid updates.
        Tools.ValidateConfigForUpdate(configuration, s_dal);

        bool configChanged = false; // stage5

        if (s_dal.Config.ManagerId != configuration.ManagerId)
        {
            s_dal.Config.ManagerId = configuration.ManagerId;
            configChanged = true;
        }
        if (s_dal.Config.ManagerPassword != configuration.ManagerPassword)
        {
            s_dal.Config.ManagerPassword = configuration.ManagerPassword;
            configChanged = true;
        }
        if (s_dal.Config.CompanyAddress != configuration.CompanyAddress)
        {
            s_dal.Config.CompanyAddress = configuration.CompanyAddress;
            configChanged = true;
        }
        if (s_dal.Config.MaxAirDistanceKm != configuration.MaxAirDistanceKm)
        {
            s_dal.Config.MaxAirDistanceKm = configuration.MaxAirDistanceKm;
            configChanged = true;
        }
        if (s_dal.Config.CarAverageSpeedKmh != configuration.CarAverageSpeedKmh)
        {
            s_dal.Config.CarAverageSpeedKmh = configuration.CarAverageSpeedKmh;
            configChanged = true;
        }
        if (s_dal.Config.MotorcycleAverageSpeedKmh != configuration.MotorcycleAverageSpeedKmh)
        {
            s_dal.Config.MotorcycleAverageSpeedKmh = configuration.MotorcycleAverageSpeedKmh;
            configChanged = true;
        }
        if (s_dal.Config.BicycleAverageSpeedKmh != configuration.BicycleAverageSpeedKmh)
        {
            s_dal.Config.BicycleAverageSpeedKmh = configuration.BicycleAverageSpeedKmh;
            configChanged = true;
        }
        if (s_dal.Config.TruckAverageSpeedKmh != configuration.TruckAverageSpeedKmh)
        {
            s_dal.Config.TruckAverageSpeedKmh = configuration.TruckAverageSpeedKmh;
            configChanged = true;
        }
        if (s_dal.Config.MaxSupplyRange != configuration.MaxSupplyRange)
        {
            s_dal.Config.MaxSupplyRange = configuration.MaxSupplyRange;
            configChanged = true;
        }
        if (s_dal.Config.RiskRange != configuration.RiskRange)
        {
            s_dal.Config.RiskRange = configuration.RiskRange;
            configChanged = true;
        }
        if (s_dal.Config.InactivityRange != configuration.InactivityRange)
        {
            s_dal.Config.InactivityRange = configuration.InactivityRange;
            configChanged = true;
        }

        // Notify PL only if something changed.
        if (configChanged)
            ConfigUpdatedObservers?.Invoke();
    }

    /// <summary>
    /// Resets DAL storage and triggers UI refresh via clock/config observers.
    /// </summary>
    internal static void ResetDB() //stage4-7
    {
        lock (BlMutex) //stage7
        {
            // DAL reset wipes stored entities and resets configuration counters.
            s_dal.ResetDB(); //stage4

            // Force observer notifications so PL refreshes clock/config after reset.
            AdminManager.UpdateClock(AdminManager.Now);
            AdminManager.SetConfig(AdminManager.GetConfig());
        }
    }

    /// <summary>
    /// Initializes DAL storage with sample data and triggers UI refresh via clock/config observers.
    /// </summary>
    internal static void InitializeDB() //stage4-7
    {
        lock (BlMutex) //stage7
        {
            // Seed DAL with deterministic sample data (used for demos/tests).
            DalTest.Initialization.Do(); //stage4

            // Force observer notifications so PL refreshes after initialization.
            AdminManager.UpdateClock(AdminManager.Now);
            AdminManager.SetConfig(AdminManager.GetConfig());
        }
    }

    #endregion Stage4-7

    #region Stage7 base

    /// <summary>
    /// Global BL mutex for Stage7 simulator support.
    /// Used to serialize accesses that must not overlap with simulator ticks.
    /// </summary>
    internal static readonly object BlMutex = new();

    /// <summary>
    /// Simulator thread (ticks the system clock once per second).
    /// When not null => simulator is running.
    /// </summary>
    private static volatile Thread? s_thread;

    /// <summary>
    /// Clock advance interval (in minutes) applied each simulator tick (once per second).
    /// </summary>
    private static int s_interval = 1;

    /// <summary>
    /// Cancellation flag for the simulator loop.
    /// </summary>
    private static volatile bool s_stop = false;

    [MethodImpl(MethodImplOptions.Synchronized)] //stage7
    public static void ThrowOnSimulatorIsRunning()
    {
        // Used by BL write operations to prevent changing system state while simulator is ticking.
        if (s_thread is not null)
            throw new BO.BlInvalidPerformanceWhileSimulatorRunningException("Cannot perform the operation since Simulator is running");
    }

    /// <summary>
    /// Starts the simulator.
    /// Each tick occurs once per second and advances the application clock by `interval` minutes.
    /// </summary>
    internal static void Start(int interval)
    {
        // Start simulator only if not already running.
        if (s_thread is null)
        {
            s_interval = interval;
            s_stop = false;
            s_thread = new(clockRunner) { Name = "ClockRunner" };
            s_thread.Start();
        }
    }

    /// <summary>
    /// Stops the simulator thread.
    /// </summary>
    internal static void Stop()
    {
        // Signal thread to stop and wake it if it is sleeping.
        if (s_thread is not null)
        {
            s_stop = true;
            s_thread.Interrupt();
            s_thread.Name = "ClockRunner stopped";
            s_thread = null;
        }
    }

    private static Task? _simulateTask = null;

    private static void clockRunner()
    {
        while (!s_stop)
        {
            // One tick: advance the system clock by s_interval minutes.
            UpdateClock(Now.AddMinutes(s_interval));

            // Periodic logic is triggered by UpdateClock as well; this extra call is kept from stage scaffolding.
            _ = Task.Run(() => CourierManager.DeactivateInactiveCouriers());

            // Stage7 simulation: run courier routine once per second, but never overlap executions.
            if (_simulateTask is null || _simulateTask.IsCompleted)
                _simulateTask = Task.Run(() => CourierManager.SimulateCourierRoutineAsync());

            try
            {
                // Simulator runs at1Hz (one tick per second).
                Thread.Sleep(1000);
            }
            catch (ThreadInterruptedException)
            {
                // Expected when Stop() interrupts the sleep.
            }
        }
    }

    #endregion Stage7 base
}
