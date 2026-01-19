using BO;

namespace BlApi;

public interface IOrder : IObservable
{
    /// <summary>
    /// Returns a summary matrix for orders (used by manager dashboard).
    /// </summary>
    int[] GetOrderSummary(int requesterId);

    /// <summary>
    /// Returns orders list with optional filtering and sorting.
    /// Filter values are passed as object and cast based on `filterBy`.
    /// </summary>
    IEnumerable<BO.OrderInList> GetOrdersList(
        int requesterId,
        BO.OrderInListFilterBy? filterBy,
        object? filterValue,
        BO.OrderInListSortBy? sortBy);

    /// <summary>
    /// Returns full order details, including derived lifecycle status and delivery history.
    /// </summary>
    BO.Order GetOrderDetails(int orderId, int requesterId);

    /// <summary>
    /// Updates order details (sync version).
    /// Subject to authorization and simulator restrictions.
    /// </summary>
    void UpdateOrderDetails(BO.Order order, int requesterId);

    /// <summary>
    /// Updates order details (async version). May geocode address and cache route distances.
    /// </summary>
    Task UpdateOrderDetailsAsync(BO.Order order, int requesterId);

    /// <summary>
    /// Cancels the order if allowed by business rules.
    /// </summary>
    void CancelOrder(int orderId, int requesterId);

    /// <summary>
    /// Deletes order (may be prohibited by business rules).
    /// </summary>
    void DeleteOrder(int orderId, int requesterId);

    /// <summary>
    /// Adds a new order (sync version).
    /// </summary>
    void AddOrder(BO.Order order, int requesterId);

    /// <summary>
    /// Adds a new order (async version). Typically geocodes address and caches route distances.
    /// </summary>
    Task AddOrderAsync(BO.Order order, int requesterId);

    /// <summary>
    /// Marks a delivery assigned to a courier as completed successfully (Delivered).
    /// </summary>
    void CompleteOrderHandling(int requesterId, int courierId, int deliveryId);

    /// <summary>
    /// Assigns an order to a courier (creates a new delivery attempt).
    /// </summary>
    void ChooseOrderForTreatment(int requesterId, int courierId, int orderId);

    /// <summary>
    /// Returns closed deliveries for a courier (history).
    /// </summary>
    IEnumerable<BO.ClosedDeliveryInList> GetClosedDeliveriesList(
        int requesterId,
        int courierId,
        OrderType? filterByType,
        BO.ClosedDeliveryInListSortBy? sortBy);

    /// <summary>
    /// Returns open orders that a courier can choose from.
    /// </summary>
    IEnumerable<BO.OpenOrderInList> GetOpenOrdersForCourierSelection(
        int requesterId,
        int courierId,
        OrderType? orderTypeToFilterBy,
        OpenOrderInListSortBy? sortBy);

    /// <summary>
    /// Finishes a delivery with a specific end status.
    /// </summary>
    /// <param name="courierId">ID of the courier completing the delivery</param>
    /// <param name="deliveryId">ID of the delivery to complete</param>
    /// <param name="status">Final delivery status (DO.OrderStatus)</param>
    void FinishDeliveryWithStatus(int courierId, int deliveryId, DO.OrderStatus status);
}
