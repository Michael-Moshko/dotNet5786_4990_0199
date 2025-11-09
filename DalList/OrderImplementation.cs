namespace Dal;
using DalApi;
using DO;
using System.Collections.Generic;
using System.Linq;

///--- I give copilot the insturctors to complete the code below --- 
/// <summary>
/// Implementation of the IOrder interface for managing orders.
/// Provides CRUD operations (Create, Read, Update, Delete) on a static list of orders.
/// </summary>
internal class OrderImplementation : IOrder
{
    /// <summary>
    /// Adds a new order to the DataSource.
    /// Checks if an order with the same Id already exists to prevent duplicates.
    /// </summary>
    /// <param name="item">The new order to add</param>
    /// <exception cref="DuplicateWaitObjectException">Thrown if an order with the same Id already exists</exception>
    public void Create(Order item)
    {
        // Check if an order with the same Id already exists
        if (Read(item.Id) != null)
            throw new DalAlreadyExistsException($"Order with Id {item.Id} already exists.");

        // Add the order to the list if it exists
        if (DataSource.s_Orders != null)
            DataSource.s_Orders.Add(item);
    }

    /// <summary>
    /// Deletes an order by Id.
    /// </summary>
    /// <param name="id">The Id of the order to delete</param>
    /// <exception cref="KeyNotFoundException">Thrown if the list is null or the order is not found</exception>
    public void Delete(int id)
    {
        // If the list is null, throw an exception
        if (DataSource.s_Orders == null)
            throw new DalDoesNotFoundException($"Order with Id {id} not found.");

        // Search for the order by Id and remove it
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
    /// Deletes all orders from the DataSource.
    /// </summary>
    public void DeleteAll()
    {
        // Clear the list if it exists
        if (DataSource.s_Orders != null)
            DataSource.s_Orders.Clear();
    }

    /// <summary>
    /// Reads and returns an order by Id.
    /// </summary>
    /// <param name="id">The Id of the order to read</param>
    /// <returns>The order if found; otherwise, null</returns>
    public Order? Read(int id)
    {
        return DataSource.s_Orders?.FirstOrDefault(order => order.Id == id);
    }
    public Order? Read(Func<Order, bool> filter)
    {
        if (DataSource.s_Orders == null)
            return null;

        return DataSource.s_Orders.FirstOrDefault(filter);
    }
    /// <summary>
    /// Returns a list of all orders.
    /// </summary>
    /// <returns>A new list containing all orders, or an empty list if none exist</returns>
    public IEnumerable<Order> ReadAll(Func<Order, bool>? filter = null)
    => filter != null
            ? from item in DataSource.s_Orders
              where filter(item)
              select item
            : from item in DataSource.s_Orders
              select item;

    /// <summary>
    /// Updates an existing order in the DataSource.
    /// </summary>
    /// <param name="item">The order object with updated information</param>
    /// <exception cref="KeyNotFoundException">Thrown if the order is not found in the list</exception>
    public void Update(Order item)
    {
        if (DataSource.s_Orders == null)
            throw new DalDoesNotFoundException($"Order with Id {item.Id} not found.");

        // Find the order by Id and update it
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
