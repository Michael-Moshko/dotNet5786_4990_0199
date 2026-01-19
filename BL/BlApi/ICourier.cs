namespace BlApi;

public interface ICourier : IObservable
{
    /// <summary>
    /// Attempts to authenticate a user and returns the account type (e.g., "Courier" or "Manager").
    /// </summary>
    string TryToEnterTheSystem(int? UserId, string? UserPassword);

    /// <summary>
    /// Returns a list of couriers for display.
    /// `IsActive` may be true/false/null (null => all).
    /// </summary>
    IEnumerable<BO.CourierInList> GetAllCouriers(int UserId, bool? IsActive, BO.CourierInListSortBy? courierInListSortBy);

    /// <summary>
    /// Returns full courier details.
    /// `RequesterId` is used for authorization checks.
    /// </summary>
    BO.Courier? RequestCourier(int RequesterId, int CourierId);

    /// <summary>
    /// Updates courier details.
    /// Subject to authorization rules and simulator restrictions.
    /// </summary>
    void UpdateCourier(int RequesterId, BO.Courier courier);

    /// <summary>
    /// Deletes the courier from the system (if allowed by business rules).
    /// </summary>
    void DeleteCourier(int RequesterId, int CourierId);

    /// <summary>
    /// Adds a new courier to the system.
    /// </summary>
    void AddCourier(int RequesterId, BO.Courier courier);

    /// <summary>
    /// Changes a courier password.
    /// </summary>
    void ChangePassword(int courierId, string? password);
}
