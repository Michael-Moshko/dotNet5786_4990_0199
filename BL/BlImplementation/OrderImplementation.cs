using BlApi;
using BO;
using Helpers;

namespace BlImplementation;

internal class OrderImplementation : IOrder
{
    public int[] GetOrderSummary(int requesterId)
        => OrderManager.GetOrderSummary();

    public IEnumerable<OrderInList> GetOrdersList(
        int requesterId,
        OrderInListFilterBy? filterBy,
        object? filterValue,
        OrderInListSortBy? sortBy)
    {
        if (filterValue is not null && filterBy.HasValue)
        {
            return OrderManager.GetFilteredOrdersList(requesterId, filterBy.Value);
        }
        else
        {
            return OrderManager.GetSortedOrdersList(requesterId, sortBy);
        }
    }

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
        => OrderManager.CompleteDelivery(courierId, deliveryId);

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
