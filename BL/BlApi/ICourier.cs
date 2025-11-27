namespace BlApi;

public interface ICourier
{
    string TryToEnterTheSystem(string? UserName, int? UserPassword);
    IEnumerable<BO.CourierInList> GetAllCouriers(int UserId, bool? IsActive, BO.CourierInListSortBy? courierInListSortBy);
    IEnumerable<BO.Courier> RequestCourier(int RequesterId, int CourierId); 
    void UpdateCourier(int RequesterId, BO.Courier courier);
    void DeleteCourier(int RequesterId, int CourierId);
    void AddCourier(int RequesterId, BO.Courier courier);
}
