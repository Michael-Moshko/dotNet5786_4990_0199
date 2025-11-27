
using BO;

namespace BlApi;

internal interface IOrder
{
    int[] GetOrderSummary(int requesterId);
    IEnumerable<BO.OrderInList> GetOrdersList(int requesterId,
        BO.OrderInListFilterBy? filterBy = null,
        object? filterValue = null,
        BO.OrderInListSortBy? sortBy = null);
    BO.Order GetOrderDetails(int orderId, int requesterId);
    void UpdateOrderDetails(BO.Order order, int requesterId);
    void CancelOrder(int orderId, int requesterId);
    void DeleteOrder(int orderId, int requesterId);
    void AddOrder(BO.Order order, int requesterId);
    void CompleteOrderHandling(int requesterId, int courierId, int deliveryId);
    void ChooseOrderForTreatment(int requesterId , int courierId, int orderId);
    IEnumerable<BO.ClosedDeliveryInList> GetClosedDeliveriesList(
        int requesterId,
        int courierId,
        OrderType? filterByType = null,
        BO.ClosedDeliveryInListSortBy? sortBy = null);
    IEnumerable<BO.OpenOrderInList> GetOpenOrdersForCourierSelection(
    int requesterId,                    
    int courierId,                      
    bool onlyWithinPersonalMaxDistance,
    BO.OpenOrderInListSortBy? sortBy = null);
}
