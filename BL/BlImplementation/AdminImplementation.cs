using BlApi;
using Helpers;
namespace BlImplementation;

internal class AdminImplementation : IAdmin
{
    public void ResetDB()
    {
        AdminManager.ResetDB();
    }
    public void InitializeDB()
    {
        AdminManager.InitializeDB();
    }
    public DateTime GetClock() 
    {
        return AdminManager.Now;
    }
    public void ForwardClock(BO.TimeUnit unit) //stage 4
    {
        AdminManager.UpdateClock(unit switch
        {
            BO.TimeUnit.MINUTE => AdminManager.Now.AddMinutes(1),
            BO.TimeUnit.HOUR => AdminManager.Now.AddHours(1),
            BO.TimeUnit.DAY => AdminManager.Now.AddDays(1),
            BO.TimeUnit.MONTH => AdminManager.Now.AddMonths(1),
            BO.TimeUnit.YEAR => AdminManager.Now.AddYears(1),
            _ => DateTime.MinValue
        });
    }
    public BO.Config GetConfig() => AdminManager.GetConfig();
    
    public void SetConfig(BO.Config configuration) =>
        AdminManager.SetConfig(configuration);
    
}
