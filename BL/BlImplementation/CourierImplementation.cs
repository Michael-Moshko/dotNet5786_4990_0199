using BlApi;
using Helpers;
namespace BlImplementation;

internal class CourierImplementation : ICourier
{
    public void ChangePassword(int courierID, string? password)
    {
        AdminManager.ThrowOnSimulatorIsRunning();  //stage 7
        if (string.IsNullOrWhiteSpace(password))
        {
            throw new ArgumentException("Password cannot be null or empty");
        }

        // Send plain password to CourierManager - it will handle encoding
        CourierManager.UpdatePassword(courierID, password);
    }

    public string TryToEnterTheSystem(int? UserId, string? UserPassword)
    {
        if (UserId is null || UserPassword is null)
        {
            throw new ArgumentNullException("User id or password cannot be null");
        }
        return CourierManager.GetUserType(UserId.Value, UserPassword);
    }

    public IEnumerable<BO.CourierInList> GetAllCouriers(int UserId, bool? IsActive, BO.CourierInListSortBy? courierInListSortBy)
    {
        var allCouriersInList = CourierManager.CreateEnumerableForCourierInList();
        
        // Filter by IsActive if the parameter is not null
        if (IsActive.HasValue)
        {
            allCouriersInList = allCouriersInList.Where(c => c.IsActive == IsActive.Value);
        }
        
        return courierInListSortBy switch
        {
            BO.CourierInListSortBy.CourierId => allCouriersInList.OrderBy(c => c.CourierID),
            BO.CourierInListSortBy.CourierName => allCouriersInList.OrderBy(c => c.CourierName),
            BO.CourierInListSortBy.VehicleType => allCouriersInList.OrderBy(c => c.CourierType),
            BO.CourierInListSortBy.IsActive => allCouriersInList.OrderByDescending(c => c.IsActive),
            BO.CourierInListSortBy.TotalOrdersDeliveredInTime => allCouriersInList.OrderByDescending(c => c.TotalOrdersDeliveredInTime),
            BO.CourierInListSortBy.TotalOrdersDeliveredLate => allCouriersInList.OrderBy(c => c.TotalOrdersDeliveredLate),
            BO.CourierInListSortBy.IdOfOrderInDelivery => allCouriersInList.OrderBy(c => c.IdOfOrderInDelivery.HasValue).ThenBy(c => c.IdOfOrderInDelivery),
            _ => allCouriersInList.OrderBy(c => c.CourierID)
        };
    }

    public BO.Courier? RequestCourier(int RequesterId, int CourierId)
    {
        return CourierManager.CreateCourier(CourierId) ?? throw new ArgumentException("Courier not found");
    }

    public void UpdateCourier(int RequesterId, BO.Courier courier)
    {
        AdminManager.ThrowOnSimulatorIsRunning();  //stage 7
        CourierManager.UpdateCourier(RequesterId, courier.Id, courier);
    }
    public void DeleteCourier(int RequesterId, int CourierId)
    {
        AdminManager.ThrowOnSimulatorIsRunning();  //stage 7
        CourierManager.DeleteCourier(CourierId);
    }
    public void AddCourier(int RequesterId, BO.Courier courier)
    {
        AdminManager.ThrowOnSimulatorIsRunning();  //stage 7
        CourierManager.AddNewCourier(courier);
    }

    #region Stage 5
    public void AddObserver(Action listObserver) =>
        CourierManager.Observers.AddListObserver(listObserver); //stage 5
    public void AddObserver(int id, Action observer) =>
        CourierManager.Observers.AddObserver(id, observer); //stage 5
    public void RemoveObserver(Action listObserver) =>
        CourierManager.Observers.RemoveListObserver(listObserver); //stage 5
    public void RemoveObserver(int id, Action observer) =>
        CourierManager.Observers.RemoveObserver(id, observer); //stage 5
    #endregion Stage 5
}
