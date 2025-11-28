using BlApi;
using Helpers;
namespace BlImplementation;

internal class CourierImplementation : ICourier
{
    public string TryToEnterTheSystem(string? UserName, int? UserPassword)
    {
        if (UserName is null || UserPassword is null)
        {
            throw new ArgumentNullException("Username or password cannot be null");
        }
        return CourierManager.GetUserType(UserPassword.Value);
    }

    public IEnumerable<BO.CourierInList> GetAllCouriers(int UserId, bool? IsActive, BO.CourierInListSortBy? courierInListSortBy)
    {
        var allCouriersInList = CourierManager.CreateEnumerableForCourierInList();
          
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
        CourierManager.UpdateCourier(RequesterId, courier.Id, courier);
    }
    public void DeleteCourier(int RequesterId, int CourierId)
    {
        CourierManager.DeleteCourier(CourierId);
    }
    public void AddCourier(int RequesterId, BO.Courier courier)
    {
        CourierManager.AddNewCourier(courier);
    }
}
