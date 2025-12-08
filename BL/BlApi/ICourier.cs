namespace BlApi;

public interface ICourier : IObservable
{
    string TryToEnterTheSystem(int? UserId, string? UserPassword);
    IEnumerable<BO.CourierInList> GetAllCouriers(int UserId, bool? IsActive, BO.CourierInListSortBy? courierInListSortBy);
    BO.Courier? RequestCourier(int RequesterId, int CourierId); 
    void UpdateCourier(int RequesterId, BO.Courier courier);
    void DeleteCourier(int RequesterId, int CourierId);
    void AddCourier(int RequesterId, BO.Courier courier);
    void ChangePassword(int courierId, string? password);


}
