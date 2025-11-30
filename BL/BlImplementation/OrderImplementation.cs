using BlApi;
using BO;
using Helpers;

namespace BlImplementation;

internal class OrderImplementation : IOrder
{
    public int[] GetOrderSummary(int requesterId)
        => OrderManager.GetOrderSummary(requesterId);

    public IEnumerable<OrderInList> GetOrdersList(
        int requesterId,
        OrderInListFilterBy? filterBy,
        object? filterValue,
        OrderInListSortBy? sortBy)
        => OrderManager.GetOrdersList(requesterId, filterBy, filterValue, sortBy);

    public Order GetOrderDetails(int orderId, int requesterId)
        => OrderManager.GetOrderDetails(orderId, requesterId);

    public void UpdateOrderDetails(Order order, int requesterId)
        => OrderManager.UpdateOrderDetails(order, requesterId);

    public void CancelOrder(int orderId, int requesterId)
        => OrderManager.CancelOrder(orderId, requesterId);

    public void DeleteOrder(int orderId, int requesterId)
        => OrderManager.DeleteOrder(orderId, requesterId);

    public void AddOrder(Order order, int requesterId)
        => OrderManager.AddOrder(order, requesterId);

    public void CompleteOrderHandling(int requesterId, int courierId, int deliveryId)
        => OrderManager.CompleteOrderHandling(requesterId, courierId, deliveryId);

    public void ChooseOrderForTreatment(int requesterId, int courierId, int orderId)
        => OrderManager.ChooseOrderForTreatment(requesterId, courierId, orderId);

    public IEnumerable<ClosedDeliveryInList> GetClosedDeliveriesList(
        int requesterId,
        int courierId,
        OrderType? filterByType,
        ClosedDeliveryInListSortBy? sortBy)
        => OrderManager.GetClosedDeliveriesList(requesterId, courierId, filterByType, sortBy);

    public IEnumerable<OpenOrderInList> GetOpenOrdersForCourierSelection(
        int requesterId,
        int courierId,
        bool onlyWithinPersonalMaxDistance,
        OpenOrderInListSortBy? sortBy)
        => OrderManager.GetOpenOrdersForCourierSelection(
            requesterId,
            courierId,
            onlyWithinPersonalMaxDistance,
            sortBy);
}
