using BlApi;
using BO;
using Helpers;

namespace BlImplementation;

/// <summary>
/// BL facade implementation for order-related operations.
///
/// Responsibilities:
/// - Expose `OrderManager` logic via `BlApi.IOrder`
/// - Apply list-level filtering/sorting for PL queries
/// - Enforce simulator restriction on write operations (Stage7)
/// - Expose observer registration (Stage5)
/// </summary>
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
        // Base query (read-only): bring list from BL manager.
        var orders = OrderManager.GetAllOrdersList();

        // Apply filter if specified.
        if (filterBy.HasValue && filterValue != null)
        {
            orders = filterBy.Value switch
            {
                OrderInListFilterBy.OrderId => orders.Where(o => o.OrderId == (int)filterValue),
                OrderInListFilterBy.DeliveryId => orders.Where(o => o.DeliveryId == (int?)filterValue),
                OrderInListFilterBy.OrderType => orders.Where(o => o.OrderType == (OrderType)filterValue),
                OrderInListFilterBy.OrderStatus => orders.Where(o => o.OrderStatus == (OrderStatus)filterValue),
                OrderInListFilterBy.ScheduleStatus => orders.Where(o => o.ScheduleStatus == (ScheduleStatus)filterValue),
                _ => orders
            };
        }

        // Apply sort - default to OrderStatus if not specified.
        var sortByValue = sortBy ?? OrderInListSortBy.OrderStatus;

        orders = sortByValue switch
        {
            OrderInListSortBy.OrderId => orders.OrderBy(o => o.OrderId),
            OrderInListSortBy.DeliveryId => orders.OrderBy(o => o.DeliveryId),
            OrderInListSortBy.OrderType => orders.OrderBy(o => o.OrderType),
            OrderInListSortBy.AirDistance => orders.OrderBy(o => o.AirDistance),
            OrderInListSortBy.OrderStatus => orders.OrderBy(o => o.OrderStatus),
            OrderInListSortBy.ScheduleStatus => orders.OrderBy(o => o.ScheduleStatus),
            OrderInListSortBy.TimeLeft => orders.OrderBy(o => o.TimeLeft),
            _ => orders.OrderBy(o => o.OrderStatus)
        };

        return orders;
    }

    public Order GetOrderDetails(int orderId, int requesterId)
        => OrderManager.GetOrderDetails(orderId, requesterId);

    public void UpdateOrderDetails(Order order, int requesterId) {
        // Write operation => forbidden while simulator is running.
        AdminManager.ThrowOnSimulatorIsRunning();
        OrderManager.UpdateOrderDetails(order, requesterId);
        }

    public void CancelOrder(int orderId, int requesterId)
    {
        AdminManager.ThrowOnSimulatorIsRunning();
        OrderManager.CancelOrder(orderId, requesterId);
    }

    public void DeleteOrder(int orderId, int requesterId)
    { AdminManager.ThrowOnSimulatorIsRunning();
        OrderManager.DeleteOrder(orderId, requesterId);
    }

    public void AddOrder(Order order, int requesterId)
    {
        AdminManager.ThrowOnSimulatorIsRunning();
        OrderManager.AddOrder(order, requesterId);
    }

    public void CompleteOrderHandling(int requesterId, int courierId, int deliveryId)
    {
        AdminManager.ThrowOnSimulatorIsRunning();
        OrderManager.CompleteDelivery(courierId, deliveryId);
    }

    public void ChooseOrderForTreatment(int requesterId, int courierId, int orderId)
    {
        AdminManager.ThrowOnSimulatorIsRunning();
        OrderManager.ChooseOrderForTreatment(requesterId, courierId, orderId);
    }

    public IEnumerable<ClosedDeliveryInList> GetClosedDeliveriesList(
        int requesterId,
        int courierId,
        OrderType? filterByType,
        ClosedDeliveryInListSortBy? sortBy)
    {
        // BL manager returns closed deliveries for courier; facade applies UI filtering/sorting.
        var closedDeliveries = OrderManager.GetClosedDeliveriesForCourier(courierId);

        if (filterByType.HasValue)
        {
            closedDeliveries = closedDeliveries.Where(d => d.OrderType == filterByType.Value);
        }

        var sortByValue = sortBy ?? ClosedDeliveryInListSortBy.OrderEndStatus;
        closedDeliveries = sortByValue switch
        {
            ClosedDeliveryInListSortBy.DeliveryId => closedDeliveries.OrderBy(d => d.DeliveryId),
            ClosedDeliveryInListSortBy.OrderId => closedDeliveries.OrderBy(d => d.OrderId),
            ClosedDeliveryInListSortBy.OrderType => closedDeliveries.OrderBy(d => d.OrderType),
            ClosedDeliveryInListSortBy.CourierType => closedDeliveries.OrderBy(d => d.CourierType),
            ClosedDeliveryInListSortBy.DeliveryDistanceByCourier => closedDeliveries.OrderBy(d => d.DeliveryDistanceByCourier),
            ClosedDeliveryInListSortBy.DeliveryTotalTime => closedDeliveries.OrderBy(d => d.DeliveryTotalTime),
            ClosedDeliveryInListSortBy.OrderEndStatus => closedDeliveries.OrderBy(d => d.OrderEndStatus),
            _ => closedDeliveries.OrderBy(d => d.OrderEndStatus)
        };

        return closedDeliveries;
    }

    public IEnumerable<OpenOrderInList> GetOpenOrdersForCourierSelection(
        int requesterId,
        int courierId,
        OrderType? orderTypeToFilterBy,
        OpenOrderInListSortBy? sortBy)
    {
        // BL manager computes which open orders are pickable for a courier.
        var openOrders = OrderManager.GetOpenOrdersForCourierSelection(courierId, true);

        if (orderTypeToFilterBy.HasValue)
        {
            openOrders = openOrders.Where(o => o.OrderType == orderTypeToFilterBy.Value);
        }

        var sortByValue = sortBy ?? OpenOrderInListSortBy.ScheduleStatusNow;
        openOrders = sortByValue switch
        {
            OpenOrderInListSortBy.CourierId => openOrders.OrderBy(o => o.CourierId),
            OpenOrderInListSortBy.OrderId => openOrders.OrderBy(o => o.OrderId),
            OpenOrderInListSortBy.OrderType => openOrders.OrderBy(o => o.OrderType),
            OpenOrderInListSortBy.IsBreakable => openOrders.OrderBy(o => o.IsBreakable),
            OpenOrderInListSortBy.AirDistance => openOrders.OrderBy(o => o.DeliveryAirDistance),
            OpenOrderInListSortBy.ActualDistance => openOrders.OrderBy(o => o.DeliveryDistanceByCourier),
            OpenOrderInListSortBy.ActualTimeEstimate => openOrders.OrderBy(o => o.ActualTimeEstimate),
            OpenOrderInListSortBy.ScheduleStatusNow => openOrders.OrderBy(o => o.ScheduleStatusNow),
            _ => openOrders.OrderBy(o => o.ScheduleStatusNow)
        };

        return openOrders;
    }

    public void FinishDeliveryWithStatus(int courierId, int deliveryId, DO.OrderStatus status)
    {
        AdminManager.ThrowOnSimulatorIsRunning();
        OrderManager.FinishDeliveryWithStatus(courierId, deliveryId, status);
    }

    #region Stage5 Observers
    public void AddObserver(Action listObserver) =>
        OrderManager.Observers.AddListObserver(listObserver);
    public void AddObserver(int id, Action observer) =>
        OrderManager.Observers.AddObserver(id, observer);
    public void RemoveObserver(Action listObserver) =>
        OrderManager.Observers.RemoveListObserver(listObserver);
    public void RemoveObserver(int id, Action observer) =>
        OrderManager.Observers.RemoveObserver(id, observer);
    #endregion

    public async Task AddOrderAsync(Order order, int requesterId)
    {
        // Async write path (still prohibits simulator running).
        AdminManager.ThrowOnSimulatorIsRunning();
        await OrderManager.AddOrderAsync(order, requesterId);
    }

    public async Task UpdateOrderDetailsAsync(Order order, int requesterId)
    {
        AdminManager.ThrowOnSimulatorIsRunning();
        await OrderManager.UpdateOrderDetailsAsync(order, requesterId);
    }
}
