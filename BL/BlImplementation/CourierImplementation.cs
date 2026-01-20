using BlApi;
using Helpers;
namespace BlImplementation;

/// <summary>
/// Facade implementation for courier-related operations in the Business Logic layer.
/// 
/// <para><b>Responsibilities:</b></para>
/// <list type="bullet">
/// <item><description>Validates input parameters before delegating to managers</description></item>
/// <item><description>Enforces simulator runtime restrictions on write operations</description></item>
/// <item><description>Delegates core business logic to <c>CourierManager</c></description></item>
/// <item><description>Handles list sorting and filtering for UI presentation</description></item>
/// <item><description>Implements observer pattern for real-time updates (Stage5)</description></item>
/// </list>
/// 
/// <para><b>Key Operations:</b></para>
/// <list type="bullet">
/// <item><description><b>Authentication:</b> Login validation via <c>TryToEnterTheSystem</c></description></item>
/// <item><description><b>CRUD:</b> Add, retrieve, update, delete couriers with authorization checks</description></item>
/// <item><description><b>Queries:</b> Get filtered/sorted courier lists</description></item>
/// <item><description><b>Security:</b> Password changes with validation and encoding</description></item>
/// <item><description><b>Observability:</b> Subscribe/unsubscribe to entity and list changes</description></item>
/// </list>
/// 
/// <para><b>Design Notes:</b></para>
/// <list type="bullet">
/// <item><description>Read operations (e.g., <c>GetAllCouriers</c>, <c>TryToEnterTheSystem</c>) bypass simulator checks</description></item>
/// <item><description>Write operations (add/update/delete/password change) throw if simulator is active</description></item>
/// <item><description>Sorting logic resides at facade level for separation of concerns</description></item>
/// </list>
/// </summary>
/// <remarks>
/// This class acts as the primary entry point from the Presentation Layer for all courier-related workflows.
/// It enforces business rules and delegates data access operations to <c>CourierManager</c>.
/// </remarks>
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
