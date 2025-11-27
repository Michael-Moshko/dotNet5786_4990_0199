namespace BlApi;

internal interface IAdmin
{
    void ResetDB(); //stage 4
    void InitializeDB(); //stage 4
    DateTime GetClock(); //stage 4
    void ForwardClock(BO.TimeUnit unit);//stage 4
    BO.Config GetConfig(); //stage 4
    void SetConfig(BO.Config configuration); //stage 4
}
