using BO;

namespace BlApi;

public interface IOrder : IObservable
{
    int[] GetOrderSummary(int requesterId);
    IEnumerable<BO.OrderInList> GetOrdersList(int requesterId,
        BO.OrderInListFilterBy? filterBy,
        object? filterValue,
        BO.OrderInListSortBy? sortBy);
    BO.Order GetOrderDetails(int orderId, int requesterId);
    void UpdateOrderDetails(BO.Order order, int requesterId);
    Task UpdateOrderDetailsAsync(BO.Order order, int requesterId);
    void CancelOrder(int orderId, int requesterId);
    void DeleteOrder(int orderId, int requesterId);
    void AddOrder(BO.Order order, int requesterId);
    Task AddOrderAsync(BO.Order order, int requesterId);
    void CompleteOrderHandling(int requesterId, int courierId, int deliveryId);
    void ChooseOrderForTreatment(int requesterId , int courierId, int orderId);
    IEnumerable<BO.ClosedDeliveryInList> GetClosedDeliveriesList(
        int requesterId,
        int courierId,
        OrderType? filterByType,
        BO.ClosedDeliveryInListSortBy? sortBy);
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
