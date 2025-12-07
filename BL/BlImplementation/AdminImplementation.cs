using BlApi;
using Helpers;
using BO;
using static Helpers.AdminManager;

internal class AdminImplementation : IAdmin
{
    private readonly static DalApi.IDal s_dal = DalApi.Factory.Get;
    public void ResetDB()
    {
        s_dal.ResetDB();
    }
    public void InitializeDB()
    {
        DalTest.Initialization.Do(); ;
    }
    public DateTime GetClock() 
    {
        return AdminManager.Now;
    }
    public void ForwardClock(TimeUnit unit)
    {
        switch (unit)
        {
            case TimeUnit.MINUTE:
                    s_dal.Config.Clock = s_dal.Config.Clock.AddMinutes(1);
                break;
            case TimeUnit.HOUR:
                    s_dal.Config.Clock = s_dal.Config.Clock.AddHours(1);
                break;
            case TimeUnit.DAY:
                    s_dal.Config.Clock = s_dal.Config.Clock.AddDays(1);
                break;
            case TimeUnit.MONTH:
                    s_dal.Config.Clock = s_dal.Config.Clock.AddMonths(1);
                break;
            case TimeUnit.YEAR:
                    s_dal.Config.Clock = s_dal.Config.Clock.AddYears(1);
                break;
            default:
                break;
    }
    }
    public BO.Config GetConfig() => AdminManager.GetConfig();
    
    public void SetConfig(BO.Config configuration) =>
        AdminManager.SetConfig(configuration);

    #region Stage 5
    public void AddClockObserver(Action clockObserver) =>
    AdminManager.ClockUpdatedObservers += clockObserver;
    public void RemoveClockObserver(Action clockObserver) =>
    AdminManager.ClockUpdatedObservers -= clockObserver;
    public void AddConfigObserver(Action configObserver) =>
   AdminManager.ConfigUpdatedObservers += configObserver;
    public void RemoveConfigObserver(Action configObserver) =>
    AdminManager.ConfigUpdatedObservers -= configObserver;
    #endregion Stage 5


}
