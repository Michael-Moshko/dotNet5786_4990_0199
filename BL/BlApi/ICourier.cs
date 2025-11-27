using BO;

namespace BlApi;

public interface ICourier
{
    void TryToEnterTheSystem(string? UserName, int? UserPassword);
    string CheckTheUserRule(string? UserName, int? UserPassword);
    IEnumerable<BO.CourierInList> GetAllCouriers(int UserId, bool? IsActive, CourierInListSortBy? courierInListSortBy);
    IEnumerable<BO.Courier> RequestCourier(int RequesterId, int CourierId); 
    void UpdateCourier(int RequesterId, BO.Courier courier);
    void DeleteCourier(int RequesterId, int CourierId);
    void AddCourier(int RequesterId, BO.Courier courier);
}
