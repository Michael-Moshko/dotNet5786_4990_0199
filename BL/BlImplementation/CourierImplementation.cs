using BlApi;
using Helpers;
namespace BlImplementation;

internal class CourierImplementation : ICourier
{
    string TryToEnterTheSystem(string? UserName, int? UserPassword)
    {
        if (UserName is null || UserPassword is null)
        {
            throw new ArgumentNullException("Username or password cannot be null");
        }
        return CourierManager.GetUserType(UserPassword.Value);
    }

    IEnumerable<BO.CourierInList> GetAllCouriers(int UserId, bool? IsActive, BO.CourierInListSortBy? courierInListSortBy)
    {
        if (IsActive == null)
            return courierInListSortBy;
    }

    IEnumerable<BO.Courier> RequestCourier(int RequesterId, int CourierId)
    {

    }

    void UpdateCourier(int RequesterId, BO.Courier courier)
    {

    }
    void DeleteCourier(int RequesterId, int CourierId)
    {

    }
    void AddCourier(int RequesterId, BO.Courier courier)
    {

    }
}
