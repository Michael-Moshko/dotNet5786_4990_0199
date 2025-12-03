namespace Dal;
using DalApi;
using DO;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Implementation of the IOrder interface for managing orders in a static list-based data store.
/// This class provides CRUD (Create, Read, Update, Delete) operations for Order entities.
/// </summary>
/// <remarks>
/// This implementation uses the DataSource.s_Orders static list as the underlying storage.
/// All operations check for null data source and handle edge cases appropriately.
/// </remarks>
internal class OrderImplementation : IOrder
{
    /// <summary>
    /// Creates a new order in the data store.
    /// </summary>
    /// <param name="item">The order to be created. If ID is 0, it will be auto-generated.</param>
    /// <exception cref="DalAlreadyExistsException">Thrown when an order with the same ID already exists.</exception>
    /// <remarks>
    /// The method first checks for duplicates before adding the new order.
    /// If the data source is null, the order will not be added.
    /// If item.Id is 0, a new ID will be auto-generated from Config.NextOrderId.
    /// </remarks>
    public void Create(Order item)
    {
        // Auto-generate ID if it's 0
        if (item.Id == 0)
        {
            Console.WriteLine("hiiiiiiiii");
            DO.Order newOrder = new()
            {
                Id = Config.NextOrderId,
                OrderTime = item.OrderTime,
                Latitude = item.Latitude,
                Longitude = item.Longitude,
                Address = item.Address,
                Description = item.Description,
                OrderType = item.OrderType,
                CustomerPhone = item.CustomerPhone,
                CustomerName = item.CustomerName,
                IsBreakable = item.IsBreakable,
                Weight = item.Weight
            };
            Console.WriteLine(newOrder.Id);
        }
        
        if (Read(item.Id) != null)
            throw new DalAlreadyExistsException($"Order with Id {item.Id} already exists.");

        if (DataSource.s_Orders != null)
            DataSource.s_Orders.Add(item);
    }

    /// <summary>
    /// Deletes an order from the data store using its ID.
    /// </summary>
    /// <param name="id">The unique identifier of the order to delete.</param>
    /// <exception cref="KeyNotFoundException">Thrown when either the data source is null or the specified order is not found.</exception>
    /// <remarks>
    /// The method performs a linear search through the orders list to find and remove the specified order.
    /// </remarks>
    public void Delete(int id)
    {
        if (DataSource.s_Orders == null)
            throw new DalDoesNotFoundException($"Order with Id {id} not found.");

        for (int i = 0; i < DataSource.s_Orders.Count; i++)
        {
            if (DataSource.s_Orders[i].Id == id)
            {
                DataSource.s_Orders.RemoveAt(i);
                return;
            }
        }

        // If not found, throw an exception
        throw new DalDoesNotFoundException($"Order with Id {id} not found.");
    }

    /// <summary>
    /// Removes all orders from the data store.
    /// </summary>
    /// <remarks>
    /// This operation is safe to call even if the data source is null.
    /// </remarks>
    public void DeleteAll()
    {
        if (DataSource.s_Orders != null)
            DataSource.s_Orders.Clear();
    }

    /// <summary>
    /// Retrieves an order by its unique identifier.
    /// </summary>
    /// <param name="id">The ID of the order to retrieve.</param>
    /// <returns>The matching order if found; null if not found or if the data source is null.</returns>
    public Order? Read(int id)
    {
        return DataSource.s_Orders?.FirstOrDefault(order => order.Id == id);
    }

    /// <summary>
    /// Retrieves the first order that matches the specified filter condition.
    /// </summary>
    /// <param name="filter">A predicate to evaluate against each order.</param>
    /// <returns>The first matching order if found; null if no match is found or if the data source is null.</returns>
    public Order? Read(Func<Order, bool> filter)
    {
        if (DataSource.s_Orders == null)
            return null;

        return DataSource.s_Orders.FirstOrDefault(filter);
    }

    /// <summary>
    /// Retrieves all orders that match the optional filter condition.
    /// </summary>
    /// <param name="filter">Optional predicate to filter orders. If null, returns all orders.</param>
    /// <returns>An enumerable collection of orders matching the filter, or all orders if no filter is specified.</returns>
    /// <remarks>
    /// The method uses LINQ query syntax for filtering and selection.
    /// If the data source is null, returns an empty enumerable.
    /// </remarks>
    public IEnumerable<Order> ReadAll(Func<Order, bool>? filter = null)
        => filter != null
            ? from item in DataSource.s_Orders
              where filter(item)
              select item
            : from item in DataSource.s_Orders
              select item;

    /// <summary>
    /// Updates an existing order in the data store.
    /// </summary>
    /// <param name="item">The order with updated information. The ID must match an existing order.</param>
    /// <exception cref="KeyNotFoundException">Thrown when either the data source is null or the specified order is not found.</exception>
    /// <remarks>
    /// The method performs a linear search to find and replace the existing order with the updated version.
    /// </remarks>
    public void Update(Order item)
    {
        if (DataSource.s_Orders == null)
            throw new DalDoesNotFoundException($"Order with Id {item.Id} not found.");

        for (int i = 0; i < DataSource.s_Orders.Count; i++)
        {
            if (DataSource.s_Orders[i].Id == item.Id)
            {
                DataSource.s_Orders[i] = item;
                return;
            }
        }

        // If not found, throw an exception
        throw new DalDoesNotFoundException($"Order with Id {item.Id} not found.");
    }
}
