namespace BlApi;

public interface IAdmin
{
    void ResetDB(); //stage 4
    void InitializeDB(); //stage 4
    DateTime GetClock(); //stage 4
    void ForwardClock(BO.TimeUnit unit);//stage 4
    BO.Config GetConfig(); //stage 4
    void SetConfig(BO.Config configuration); //stage 4

    #region Stage 5
    void AddConfigObserver(Action configObserver);
    void RemoveConfigObserver(Action configObserver);
    void AddClockObserver(Action clockObserver);
    void RemoveClockObserver(Action clockObserver);
    #endregion Stage 5

}
