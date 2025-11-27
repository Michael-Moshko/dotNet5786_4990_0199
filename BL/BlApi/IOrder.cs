
namespace BlApi;

internal interface IOrder
{
    int[] GetOrderSummary(int requestingCustomerId);
    IEnumerable<BO.OrderInList> GetOrdersList(int requestingCustomerId,
        BO.OrderInListFilterBy? filterBy = null,
        object? filterValue = null,
        BO.OrderInListSortBy? sortBy = null);
    BO.Order GetOrderDetails(int orderId, int requestingCustomerId);
    void UpdateOrderDetails(BO.Order order, int requestingCustomerId);


}
