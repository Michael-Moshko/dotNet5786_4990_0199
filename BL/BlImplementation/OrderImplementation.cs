using BlApi;
using BO;
using Helpers;

namespace BlImplementation;

/// <summary>
/// Business Logic facade implementation for order-related operations.
/// Acts as an intermediary between the presentation layer and the core business logic layer.
/// </summary>
/// <remarks>
/// <para><b>Architectural Responsibilities:</b></para>
/// <list type="bullet">
/// <item><description>Exposes <see cref="OrderManager"/> functionality via the <see cref="BlApi.IOrder"/> interface</description></item>
/// <item><description>Applies presentation-layer filtering and sorting for UI queries without modifying core business logic</description></item>
/// <item><description>Enforces simulator restrictions on write operations (prevents data modifications during simulation runs)</description></item>
/// <item><description>Manages observer pattern registration for real-time updates (Stage 5 requirement)</description></item>
/// </list>
/// <para><b>Design Pattern:</b> Facade Pattern - simplifies access to complex subsystem operations</para>
/// <para><b>Thread Safety:</b> Operations are delegated to underlying managers; thread safety depends on their implementation</para>
/// </remarks>
internal class OrderImplementation : IOrder
{
    /// <summary>
    /// Retrieves aggregated order statistics for administrative dashboards.
    /// </summary>
    /// <param name="requesterId">ID of the user requesting the summary (for authorization tracking)</param>
    /// <returns>
    /// An integer array containing order count statistics broken down by status or other categories.
    /// The specific indices and their meanings are defined by <see cref="OrderManager.GetOrderSummary"/>.
    /// </returns>
    /// <remarks>
    /// This is a read-only operation that does not require simulator checks.
    /// Typically used by manager/admin dashboards for quick overview metrics.
    /// </remarks>
    public int[] GetOrderSummary(int requesterId)
        => OrderManager.GetOrderSummary();

    /// <summary>
    /// Retrieves a filtered and sorted list of orders for display in list views.
    /// </summary>
    /// <param name="requesterId">ID of the user making the request (for authorization and audit logging)</param>
    /// <param name="filterBy">Optional filter criterion (e.g., by OrderId, DeliveryId, OrderType, OrderStatus, ScheduleStatus)</param>
    /// <param name="filterValue">Value to match against the specified filter criterion. Type must match the expected type for the filter.</param>
    /// <param name="sortBy">Optional sort criterion. Defaults to <see cref="OrderInListSortBy.OrderStatus"/> if not specified.</param>
    /// <returns>
    /// An enumerable collection of <see cref="OrderInList"/> objects representing orders,
    /// filtered and sorted according to the specified criteria.
    /// </returns>
    /// <remarks>
    /// <para><b>Filtering Logic:</b></para>
    /// <list type="bullet">
    /// <item><description><see cref="OrderInListFilterBy.OrderId"/> expects <paramref name="filterValue"/> as <see cref="int"/></description></item>
    /// <item><description><see cref="OrderInListFilterBy.DeliveryId"/> expects <paramref name="filterValue"/> as <see cref="int"/>?</description></item>
    /// <item><description><see cref="OrderInListFilterBy.OrderType"/> expects <paramref name="filterValue"/> as <see cref="OrderType"/></description></item>
    /// <item><description><see cref="OrderInListFilterBy.OrderStatus"/> expects <paramref name="filterValue"/> as <see cref="OrderStatus"/></description></item>
    /// <item><description><see cref="OrderInListFilterBy.ScheduleStatus"/> expects <paramref name="filterValue"/> as <see cref="ScheduleStatus"/></description></item>
    /// </list>
    /// <para>This method performs in-memory filtering/sorting on the result set from <see cref="OrderManager"/>,
    /// making it suitable for client-side UI requirements without affecting core business logic.</para>
    /// </remarks>
    public IEnumerable<OrderInList> GetOrdersList(
        int requesterId,
        OrderInListFilterBy? filterBy,
        object? filterValue,
        OrderInListSortBy? sortBy)
    {
        // Retrieve base query (read-only): bring list from BL manager.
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

    /// <summary>
    /// Retrieves comprehensive details for a specific order including full delivery history and computed status.
    /// </summary>
    /// <param name="orderId">Unique identifier of the order to retrieve</param>
    /// <param name="requesterId">ID of the user requesting the details (for authorization and audit)</param>
    /// <returns>
    /// A fully populated <see cref="Order"/> object containing customer information, delivery history,
    /// timing metrics, geographic data, and current status indicators.
    /// </returns>
    /// <remarks>
    /// This is a read-only operation. The returned object includes:
    /// <list type="bullet">
    /// <item><description>Complete delivery attempt history (<see cref="Order.DeliveriesOfThisOrder"/>)</description></item>
    /// <item><description>Computed schedule status and time remaining</description></item>
    /// <item><description>Geographic coordinates and calculated distances</description></item>
    /// </list>
    /// </remarks>
    /// <exception cref="BO.OrderNotFoundException">Thrown when the specified order ID does not exist</exception>
    public Order GetOrderDetails(int orderId, int requesterId)
        => OrderManager.GetOrderDetails(orderId, requesterId);

    /// <summary>
    /// Updates an existing order's details (synchronous version).
    /// </summary>
    /// <param name="order">Order object containing updated information. The <see cref="Order.OrderId"/> must match an existing order.</param>
    /// <param name="requesterId">ID of the user performing the update (for authorization and audit)</param>
    /// <remarks>
    /// <para><b>Restrictions:</b></para>
    /// <list type="bullet">
    /// <item><description>Forbidden while the delivery simulator is running (Stage 7 requirement)</description></item>
    /// <item><description>May be subject to additional business rule validations in <see cref="OrderManager"/></description></item>
    /// </list>
    /// <para>This method does not perform geocoding or route distance calculations.
    /// Use <see cref="UpdateOrderDetailsAsync"/> for automatic address geocoding and route caching.</para>
    /// </remarks>
    /// <exception cref="BO.SimulatorIsRunningException">Thrown when attempted during active simulation</exception>
    /// <exception cref="BO.OrderNotFoundException">Thrown when the order ID does not exist</exception>
    /// <exception cref="BO.InvalidOrderUpdateException">Thrown when update violates business rules</exception>
    public void UpdateOrderDetails(Order order, int requesterId)
    {
        // Write operation => forbidden while simulator is running.
        AdminManager.ThrowOnSimulatorIsRunning();
        OrderManager.UpdateOrderDetails(order, requesterId);
    }

    /// <summary>
    /// Cancels an order if business rules permit.
    /// </summary>
    /// <param name="orderId">Unique identifier of the order to cancel</param>
    /// <param name="requesterId">ID of the user requesting cancellation (for authorization and audit)</param>
    /// <remarks>
    /// <para><b>Cancellation Rules:</b></para>
    /// <list type="bullet">
    /// <item><description>Cannot cancel if order is already delivered or in advanced delivery stages</description></item>
    /// <item><description>Forbidden while the delivery simulator is running</description></item>
    /// </list>
    /// <para>Successful cancellation updates the order status and may trigger observer notifications.</para>
    /// </remarks>
    /// <exception cref="BO.SimulatorIsRunningException">Thrown when attempted during active simulation</exception>
    /// <exception cref="BO.OrderNotFoundException">Thrown when the order ID does not exist</exception>
    /// <exception cref="BO.CannotCancelOrderException">Thrown when cancellation is not permitted by business rules</exception>
    public void CancelOrder(int orderId, int requesterId)
    {
        AdminManager.ThrowOnSimulatorIsRunning();
        OrderManager.CancelOrder(orderId, requesterId);
    }

    /// <summary>
    /// Permanently deletes an order from the system.
    /// </summary>
    /// <param name="orderId">Unique identifier of the order to delete</param>
    /// <param name="requesterId">ID of the user requesting deletion (for authorization and audit)</param>
    /// <remarks>
    /// <para><b>Deletion Rules:</b></para>
    /// <list type="bullet">
    /// <item><description>May be prohibited if order has associated deliveries or is in certain statuses</description></item>
    /// <item><description>Forbidden while the delivery simulator is running</description></item>
    /// </list>
    /// <para><b>Warning:</b> This is a destructive operation. Consider using <see cref="CancelOrder"/> instead for audit trail preservation.</para>
    /// </remarks>
    /// <exception cref="BO.SimulatorIsRunningException">Thrown when attempted during active simulation</exception>
    /// <exception cref="BO.OrderNotFoundException">Thrown when the order ID does not exist</exception>
    /// <exception cref="BO.CannotDeleteOrderException">Thrown when deletion violates business rules</exception>
    public void DeleteOrder(int orderId, int requesterId)
    {
        AdminManager.ThrowOnSimulatorIsRunning();
        OrderManager.DeleteOrder(orderId, requesterId);
    }

    /// <summary>
    /// Creates a new order in the system (synchronous version).
    /// </summary>
    /// <param name="order">Order object containing all required order information. <see cref="Order.OrderId"/> should be 0 for new orders.</param>
    /// <param name="requesterId">ID of the user creating the order (for authorization and audit)</param>
    /// <remarks>
    /// <para><b>Restrictions:</b></para>
    /// <list type="bullet">
    /// <item><description>Forbidden while the delivery simulator is running</description></item>
    /// <item><description>Does not perform address geocoding or route distance caching</description></item>
    /// </list>
    /// <para>For automatic geocoding and route optimization, use <see cref="AddOrderAsync"/> instead.</para>
    /// </remarks>
    /// <exception cref="BO.SimulatorIsRunningException">Thrown when attempted during active simulation</exception>
    /// <exception cref="BO.InvalidOrderException">Thrown when order data fails validation</exception>
    public void AddOrder(Order order, int requesterId)
    {
        AdminManager.ThrowOnSimulatorIsRunning();
        OrderManager.AddOrder(order, requesterId);
    }

    /// <summary>
    /// Marks a delivery as successfully completed.
    /// </summary>
    /// <param name="requesterId">ID of the user confirming completion (typically a manager or the courier)</param>
    /// <param name="courierId">ID of the courier who completed the delivery</param>
    /// <param name="deliveryId">ID of the delivery being completed</param>
    /// <remarks>
    /// <para>This method:</para>
    /// <list type="bullet">
    /// <item><description>Sets the delivery end status to <see cref="OrderStatus.Delivered"/></description></item>
    /// <item><description>Updates the order status accordingly</description></item>
    /// <item><description>Records completion timestamp and metrics</description></item>
    /// <item><description>Triggers observer notifications for UI updates</description></item>
    /// </list>
    /// <para><b>Restriction:</b> Forbidden while the delivery simulator is running.</para>
    /// </remarks>
    /// <exception cref="BO.SimulatorIsRunningException">Thrown when attempted during active simulation</exception>
    /// <exception cref="BO.DeliveryNotFoundException">Thrown when the delivery ID does not exist</exception>
    /// <exception cref="BO.InvalidDeliveryStateException">Thrown when delivery is not in a completable state</exception>
    public void CompleteOrderHandling(int requesterId, int courierId, int deliveryId)
    {
        AdminManager.ThrowOnSimulatorIsRunning();
        OrderManager.CompleteDelivery(courierId, deliveryId);
    }

    /// <summary>
    /// Assigns an open order to a courier, creating a new delivery attempt.
    /// </summary>
    /// <param name="requesterId">ID of the user making the assignment (typically a manager or the courier themselves)</param>
    /// <param name="courierId">ID of the courier being assigned the order</param>
    /// <param name="orderId">ID of the order to assign</param>
    /// <remarks>
    /// <para>This method:</para>
    /// <list type="bullet">
    /// <item><description>Creates a new delivery record linking the courier to the order</description></item>
    /// <item><description>Updates order status to reflect assignment</description></item>
    /// <item><description>Validates courier capacity and order eligibility</description></item>
    /// <item><description>Triggers observer notifications</description></item>
    /// </list>
    /// <para><b>Business Rules:</b></para>
    /// <list type="bullet">
    /// <item><description>Courier must have capacity for the order weight/type</description></item>
    /// <item><description>Order must be in an assignable state</description></item>
    /// <item><description>Forbidden while the delivery simulator is running</description></item>
    /// </list>
    /// </remarks>
    /// <exception cref="BO.SimulatorIsRunningException">Thrown when attempted during active simulation</exception>
    /// <exception cref="BO.OrderNotFoundException">Thrown when the order ID does not exist</exception>
    /// <exception cref="BO.CourierNotFoundException">Thrown when the courier ID does not exist</exception>
    /// <exception cref="BO.CannotAssignOrderException">Thrown when assignment violates business rules</exception>
    public void ChooseOrderForTreatment(int requesterId, int courierId, int orderId)
    {
        AdminManager.ThrowOnSimulatorIsRunning();
        OrderManager.ChooseOrderForTreatment(requesterId, courierId, orderId);
    }

    /// <summary>
    /// Retrieves a filtered and sorted list of completed deliveries for a specific courier's history.
    /// </summary>
    /// <param name="requesterId">ID of the user making the request (for authorization, typically the courier or a manager)</param>
    /// <param name="courierId">ID of the courier whose delivery history is being retrieved</param>
    /// <param name="filterByType">Optional filter to include only deliveries of a specific order type (e.g., only flowers or only electronics)</param>
    /// <param name="sortBy">Optional sort criteria. Defaults to <see cref="ClosedDeliveryInListSortBy.OrderEndStatus"/> if not specified.</param>
    /// <returns>
    /// An enumerable collection of <see cref="ClosedDeliveryInList"/> objects representing completed deliveries,
    /// filtered by order type if specified and sorted according to the provided criteria.
    /// </returns>
    /// <remarks>
    /// <para>This method is typically used for:</para>
    /// <list type="bullet">
    /// <item><description>Courier performance review and statistics</description></item>
    /// <item><description>Delivery history auditing</description></item>
    /// <item><description>Analytics and reporting dashboards</description></item>
    /// </list>
    /// <para>The method delegates to <see cref="OrderManager.GetClosedDeliveriesForCourier"/> to retrieve the base data,
    /// then applies presentation-layer filtering and sorting optimized for UI consumption without affecting business logic.</para>
    /// <para><b>Performance Note:</b> This performs in-memory filtering/sorting; for large datasets, consider pagination at the UI layer.</para>
    /// </remarks>
    public IEnumerable<ClosedDeliveryInList> GetClosedDeliveriesList(
        int requesterId,
        int courierId,
        OrderType? filterByType,
        ClosedDeliveryInListSortBy? sortBy)
    {
        // BL manager returns closed deliveries for courier; facade applies UI filtering/sorting.
        var closedDeliveries = OrderManager.GetClosedDeliveriesForCourier(courierId);

        // Apply optional filter by order type (e.g., show only flower deliveries)
        if (filterByType.HasValue)
        {
            closedDeliveries = closedDeliveries.Where(d => d.OrderType == filterByType.Value);
        }

        // Apply sort with default to OrderEndStatus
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

    /// <summary>
    /// Retrieves a filtered and sorted list of open orders available for a specific courier to pick up.
    /// </summary>
    /// <param name="requesterId">ID of the user making the request (typically the courier or a dispatcher)</param>
    /// <param name="courierId">ID of the courier for whom eligible orders are being retrieved</param>
    /// <param name="orderTypeToFilterBy">Optional filter to show only orders of a specific type that match courier capabilities</param>
    /// <param name="sortBy">Optional sort criteria. Defaults to <see cref="OpenOrderInListSortBy.ScheduleStatusNow"/> if not specified.</param>
    /// <returns>
    /// An enumerable collection of <see cref="OpenOrderInList"/> objects representing orders the courier can pick up,
    /// filtered and sorted according to the specified criteria.
    /// </returns>
    /// <remarks>
    /// <para>This method is critical for courier order selection screens and dispatch optimization. It:</para>
    /// <list type="bullet">
    /// <item><description>Computes which orders are pickable based on courier capacity, location, and order requirements</description></item>
    /// <item><description>Includes timing estimates and schedule status for each order</description></item>
    /// <item><description>Applies UI-level filtering and sorting without modifying core business logic</description></item>
    /// </list>
    /// <para>The underlying <see cref="OrderManager.GetOpenOrdersForCourierSelection"/> method performs complex eligibility calculations
    /// including distance, weight capacity, order type compatibility, and schedule feasibility.</para>
    /// </remarks>
    public IEnumerable<OpenOrderInList> GetOpenOrdersForCourierSelection(
        int requesterId,
        int courierId,
        OrderType? orderTypeToFilterBy,
        OpenOrderInListSortBy? sortBy)
    {
        // BL manager computes which open orders are pickable for a courier (business logic).
        var openOrders = OrderManager.GetOpenOrdersForCourierSelection(courierId, true);

        // Apply optional filter by order type
        if (orderTypeToFilterBy.HasValue)
        {
            openOrders = openOrders.Where(o => o.OrderType == orderTypeToFilterBy.Value);
        }

        // Apply sort with default to ScheduleStatusNow (prioritizes urgent orders)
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

    /// <summary>
    /// Completes a delivery with a specific end status (successful delivery, failure, customer refusal, etc.).
    /// </summary>
    /// <param name="courierId">ID of the courier completing the delivery</param>
    /// <param name="deliveryId">ID of the delivery being completed</param>
    /// <param name="status">Final delivery status from <see cref="DO.OrderStatus"/> (e.g., Delivered, CustomerUnfound, RefusedByCustomer, DeliveryFailed)</param>
    /// <remarks>
    /// <para>This method allows recording various delivery outcomes beyond simple success/failure:</para>
    /// <list type="bullet">
    /// <item><description><see cref="DO.OrderStatus.Delivered"/> - Successfully delivered</description></item>
    /// <item><description><see cref="DO.OrderStatus.CustomerUnfound"/> - Customer not at location</description></item>
    /// <item><description><see cref="DO.OrderStatus.RefusedByCustomer"/> - Customer refused delivery</description></item>
    /// <item><description><see cref="DO.OrderStatus.DeliveryFailed"/> - Other failure reasons</description></item>
    /// </list>
    /// <para>The method updates delivery records, order status, and triggers observer notifications for UI updates.</para>
    /// <para><b>Restriction:</b> Forbidden while the delivery simulator is running.</para>
    /// </remarks>
    /// <exception cref="BO.SimulatorIsRunningException">Thrown when attempted during active simulation</exception>
    /// <exception cref="BO.DeliveryNotFoundException">Thrown when the delivery ID does not exist</exception>
    /// <exception cref="BO.InvalidDeliveryStateException">Thrown when delivery is not in a completable state</exception>
    public void FinishDeliveryWithStatus(int courierId, int deliveryId, DO.OrderStatus status)
    {
        AdminManager.ThrowOnSimulatorIsRunning();
        OrderManager.FinishDeliveryWithStatus(courierId, deliveryId, status);
    }

    #region Stage5 Observers
    /// <summary>
    /// Registers an observer for list-level changes (any order in the collection changes).
    /// </summary>
    /// <param name="listObserver">Action to invoke when the order list changes</param>
    /// <remarks>
    /// Used by list windows to automatically refresh when orders are added, updated, or removed.
    /// Part of the Observer pattern implementation for real-time UI updates (Stage 5 requirement).
    /// </remarks>
    public void AddObserver(Action listObserver) =>
        OrderManager.Observers.AddListObserver(listObserver);

    /// <summary>
    /// Registers an observer for a specific order's changes.
    /// </summary>
    /// <param name="id">Order ID to observe</param>
    /// <param name="observer">Action to invoke when the specific order changes</param>
    /// <remarks>
    /// Used by detail windows to automatically refresh when the displayed order is modified elsewhere.
    /// Part of the Observer pattern implementation for real-time UI updates (Stage 5 requirement).
    /// </remarks>
    public void AddObserver(int id, Action observer) =>
        OrderManager.Observers.AddObserver(id, observer);

    /// <summary>
    /// Unregisters a list-level observer.
    /// </summary>
    /// <param name="listObserver">The observer action to remove</param>
    /// <remarks>
    /// Should be called when a list window is closed to prevent memory leaks and unnecessary updates.
    /// </remarks>
    public void RemoveObserver(Action listObserver) =>
        OrderManager.Observers.RemoveListObserver(listObserver);

    /// <summary>
    /// Unregisters an observer for a specific order.
    /// </summary>
    /// <param name="id">Order ID being observed</param>
    /// <param name="observer">The observer action to remove</param>
    /// <remarks>
    /// Should be called when a detail window is closed to prevent memory leaks and unnecessary updates.
    /// </remarks>
    public void RemoveObserver(int id, Action observer) =>
        OrderManager.Observers.RemoveObserver(id, observer);
    #endregion

    /// <summary>
    /// Creates a new order in the system asynchronously with automatic geocoding and route optimization.
    /// </summary>
    /// <param name="order">Order object containing all required information. <see cref="Order.OrderId"/> should be 0 for new orders.</param>
    /// <param name="requesterId">ID of the user creating the order (for authorization and audit)</param>
    /// <returns>A task representing the asynchronous operation</returns>
    /// <remarks>
    /// <para>This async version provides enhanced functionality:</para>
    /// <list type="bullet">
    /// <item><description>Geocodes the delivery address to latitude/longitude coordinates</description></item>
    /// <item><description>Calculates and caches walking/driving route distances for offline optimization</description></item>
    /// <item><description>Enables non-blocking UI operation during potentially slow network calls</description></item>
    /// </list>
    /// <para><b>Restriction:</b> Forbidden while the delivery simulator is running.</para>
    /// <para><b>Performance:</b> Geocoding typically takes 100-500ms depending on API provider and network latency.</para>
    /// </remarks>
    /// <exception cref="BO.SimulatorIsRunningException">Thrown when attempted during active simulation</exception>
    /// <exception cref="BO.InvalidOrderException">Thrown when order data fails validation</exception>
    /// <exception cref="BO.GeocodingException">Thrown when address cannot be geocoded</exception>
    public async Task AddOrderAsync(Order order, int requesterId)
    {
        // Async write path (still prohibits simulator running).
        AdminManager.ThrowOnSimulatorIsRunning();
        await OrderManager.AddOrderAsync(order, requesterId);
    }

    /// <summary>
    /// Updates an existing order's details asynchronously with automatic geocoding and route optimization.
    /// </summary>
    /// <param name="order">Order object containing updated information. Must have a valid <see cref="Order.OrderId"/>.</param>
    /// <param name="requesterId">ID of the user performing the update (for authorization and audit)</param>
    /// <returns>A task representing the asynchronous operation</returns>
    /// <remarks>
    /// <para>This async version provides enhanced functionality:</para>
    /// <list type="bullet">
    /// <item><description>Re-geocodes the address if it has changed</description></item>
    /// <item><description>Recalculates and updates cached route distances</description></item>
    /// <item><description>Enables non-blocking UI operation during potentially slow network calls</description></item>
    /// </list>
    /// <para><b>Restriction:</b> Forbidden while the delivery simulator is running.</para>
    /// </remarks>
    /// <exception cref="BO.SimulatorIsRunningException">Thrown when attempted during active simulation</exception>
    /// <exception cref="BO.OrderNotFoundException">Thrown when the order ID does not exist</exception>
    /// <exception cref="BO.InvalidOrderUpdateException">Thrown when update violates business rules</exception>
    /// <exception cref="BO.GeocodingException">Thrown when address cannot be geocoded</exception>
    public async Task UpdateOrderDetailsAsync(Order order, int requesterId)
    {
        AdminManager.ThrowOnSimulatorIsRunning();
        await OrderManager.UpdateOrderDetailsAsync(order, requesterId);
    }
}
