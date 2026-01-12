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
        // Get all orders from OrderManager using the correct method
        var orders = OrderManager.GetAllOrdersList();

        // Apply filter if specified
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

        // Apply sort - default to OrderStatus if not specified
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
        AdminManager.ThrowOnSimulatorIsRunning();  //stage 7
        OrderManager.UpdateOrderDetails(order, requesterId);
        }

    public void CancelOrder(int orderId, int requesterId)
    {
        AdminManager.ThrowOnSimulatorIsRunning();  //stage 7
        OrderManager.CancelOrder(orderId, requesterId);
    }

    public void DeleteOrder(int orderId, int requesterId)
    { AdminManager.ThrowOnSimulatorIsRunning();  //stage 7
        OrderManager.DeleteOrder(orderId, requesterId);
    }

    public void AddOrder(Order order, int requesterId)
    {
        AdminManager.ThrowOnSimulatorIsRunning();  //stage 7
        OrderManager.AddOrder(order, requesterId);
    }

    public void CompleteOrderHandling(int requesterId, int courierId, int deliveryId)
    {
        AdminManager.ThrowOnSimulatorIsRunning();  //stage 7
        OrderManager.CompleteDelivery(courierId, deliveryId);
    }

    public void ChooseOrderForTreatment(int requesterId, int courierId, int orderId)
    {
        AdminManager.ThrowOnSimulatorIsRunning();  //stage 7
        OrderManager.ChooseOrderForTreatment(requesterId, courierId, orderId);
    }

    public IEnumerable<ClosedDeliveryInList> GetClosedDeliveriesList(
        int requesterId,
        int courierId,
        OrderType? filterByType,
        ClosedDeliveryInListSortBy? sortBy)
    {
        // Get all closed deliveries for the courier from OrderManager
        var closedDeliveries = OrderManager.GetClosedDeliveriesForCourier(courierId);

        // Apply filter if specified
        if (filterByType.HasValue)
        {
            closedDeliveries = closedDeliveries.Where(d => d.OrderType == filterByType.Value);
        }

        // Apply sort - default to OrderEndStatus if not specified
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
        // Get all open orders from OrderManager
        var openOrders = OrderManager.GetOpenOrdersForCourierSelection(courierId, true);

        // Apply filter if specified
        if (orderTypeToFilterBy.HasValue)
        {
            openOrders = openOrders.Where(o => o.OrderType == orderTypeToFilterBy.Value);
        }

        // Apply sort - default to ScheduleStatusNow if not specified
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
        AdminManager.ThrowOnSimulatorIsRunning();  //stage 7
        OrderManager.FinishDeliveryWithStatus(courierId, deliveryId, status);
    }

    #region Stage 5
    public void AddObserver(Action listObserver) =>
        OrderManager.Observers.AddListObserver(listObserver); //stage 5
    public void AddObserver(int id, Action observer) =>
        OrderManager.Observers.AddObserver(id, observer); //stage 5
    public void RemoveObserver(Action listObserver) =>
        OrderManager.Observers.RemoveListObserver(listObserver); //stage 5
    public void RemoveObserver(int id, Action observer) =>
        OrderManager.Observers.RemoveObserver(id, observer); //stage 5
    #endregion Stage 5

    public async Task AddOrderAsync(Order order, int requesterId)
    { AdminManager.ThrowOnSimulatorIsRunning();  //stage 7}
        AdminManager.ThrowOnSimulatorIsRunning();  //stage 7
        await OrderManager.AddOrderAsync(order, requesterId);
    }

    public async Task UpdateOrderDetailsAsync(Order order, int requesterId)
    {
        AdminManager.ThrowOnSimulatorIsRunning();  //stage 7
        await OrderManager.UpdateOrderDetailsAsync(order, requesterId);
    }
}
