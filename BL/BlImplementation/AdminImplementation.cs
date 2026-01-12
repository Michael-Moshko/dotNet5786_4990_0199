using BlApi;
using Helpers;
using BO;

internal class AdminImplementation : IAdmin
{
    private readonly static DalApi.IDal s_dal = DalApi.Factory.Get;

    public void ResetDB()
    {
        AdminManager.ThrowOnSimulatorIsRunning();  //stage 7
        // Must go through AdminManager so observers (clock/config) are notified.
        AdminManager.ResetDB();
    }

    public void InitializeDB()
    {
        AdminManager.ThrowOnSimulatorIsRunning();  //stage 7
        // Must go through AdminManager so observers (clock/config) are notified.
        AdminManager.InitializeDB();
    }

    public DateTime GetClock() => AdminManager.Now;

    public void ForwardClock(TimeUnit unit)
    {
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
        AdminManager.ThrowOnSimulatorIsRunning();  //stage 7
        // Set clock to current real time and notify all clock observers.
        AdminManager.UpdateClock(DateTime.Now);
    }

    public BO.Config GetConfig() => AdminManager.GetConfig();

    public void SetConfig(BO.Config configuration)
    {
        AdminManager.ThrowOnSimulatorIsRunning();  //stage 7
        AdminManager.SetConfig(configuration);
    }

    #region Stage5
    public void AddClockObserver(Action clockObserver) =>
    AdminManager.ClockUpdatedObservers += clockObserver;
    public void RemoveClockObserver(Action clockObserver) =>
    AdminManager.ClockUpdatedObservers -= clockObserver;
    public void AddConfigObserver(Action configObserver) =>
    AdminManager.ConfigUpdatedObservers += configObserver;
    public void RemoveConfigObserver(Action configObserver) =>
    AdminManager.ConfigUpdatedObservers -= configObserver;
    #endregion Stage5
    public void StartSimulator(int interval)  //stage 7
    {
        AdminManager.ThrowOnSimulatorIsRunning();  //stage 7
        AdminManager.Start(interval); //stage 7
    }

    public void StopSimulator()  //stage 7
    {
        AdminManager.Stop(); //stage 7
    }

}
