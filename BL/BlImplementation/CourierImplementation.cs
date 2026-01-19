using BlApi;
using Helpers;
namespace BlImplementation;

/// <summary>
/// BL facade implementation for courier-related operations.
///
/// Role:
/// - Validates basic input
/// - Enforces simulator restriction for write operations (Stage7)
/// - Delegates business logic to `CourierManager`
/// </summary>
internal class CourierImplementation : ICourier
{
    public void ChangePassword(int courierID, string? password)
    {
        // Changing password mutates DAL state => forbidden while simulator is running.
        AdminManager.ThrowOnSimulatorIsRunning();

        if (string.IsNullOrWhiteSpace(password))
        {
            throw new ArgumentException("Password cannot be null or empty");
        }

        // Send plain password to CourierManager - it will validate and encode before storing.
        CourierManager.UpdatePassword(courierID, password);
    }

    public string TryToEnterTheSystem(int? UserId, string? UserPassword)
    {
        // Login is read-only; simulator restriction is not required.
        if (UserId is null || UserPassword is null)
        {
            throw new ArgumentNullException("User id or password cannot be null");
        }
        return CourierManager.GetUserType(UserId.Value, UserPassword);
    }

    public IEnumerable<BO.CourierInList> GetAllCouriers(int UserId, bool? IsActive, BO.CourierInListSortBy? courierInListSortBy)
    {
        // Read-only list; BL manager applies sorting/derived stats.
        var allCouriersInList = CourierManager.CreateEnumerableForCourierInList();
        
        // Optional activity filter.
        if (IsActive.HasValue)
        {
            allCouriersInList = allCouriersInList.Where(c => c.IsActive == IsActive.Value);
        }
        
        // Sorting is done here at facade level for list UI.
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
        // Detailed courier view; CourierManager throws if not found.
        return CourierManager.CreateCourier(CourierId) ?? throw new ArgumentException("Courier not found");
    }

    public void UpdateCourier(int RequesterId, BO.Courier courier)
    {
        AdminManager.ThrowOnSimulatorIsRunning();
        CourierManager.UpdateCourier(RequesterId, courier.Id, courier);
    }

    public void DeleteCourier(int RequesterId, int CourierId)
    {
        AdminManager.ThrowOnSimulatorIsRunning();
        CourierManager.DeleteCourier(CourierId);
    }

    public void AddCourier(int RequesterId, BO.Courier courier)
    {
        AdminManager.ThrowOnSimulatorIsRunning();
        CourierManager.AddNewCourier(courier);
    }

    #region Stage5 Observers
    public void AddObserver(Action listObserver) =>
        CourierManager.Observers.AddListObserver(listObserver);
    public void AddObserver(int id, Action observer) =>
        CourierManager.Observers.AddObserver(id, observer);
    public void RemoveObserver(Action listObserver) =>
        CourierManager.Observers.RemoveListObserver(listObserver);
    public void RemoveObserver(int id, Action observer) =>
        CourierManager.Observers.RemoveObserver(id, observer);
    #endregion
}
