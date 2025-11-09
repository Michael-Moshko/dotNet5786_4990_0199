namespace Dal;
using DalApi;
using DO;
using System.Collections.Generic;
using System.Linq;

///--- I give copilot the insturctors to complete the code below --- 
/// <summary>
/// Implementation of the IDelivery interface for managing deliveries.
/// Provides CRUD operations (Create, Read, Update, Delete) on a static list of deliveries.
/// </summary>
internal class DeliveryImplementation : IDelivery
{
    /// <summary>
    /// Adds a new delivery to the DataSource.
    /// Checks if a delivery with the same Id already exists to prevent duplicates.
    /// </summary>
    /// <param name="item">The new delivery to add</param>
    /// <exception cref="DuplicateWaitObjectException">Thrown if a delivery with the same Id already exists</exception>
    public void Create(Delivery item)
    {
        // Check if a delivery with the same Id already exists
        if (Read(item.Id) != null)
            throw new DalAlreadyExistsException($"Delivery with Id {item.Id} already exists.");

        // Add the delivery to the list if it exists
        if (DataSource.s_Deliveries != null)
            DataSource.s_Deliveries.Add(item);
    }

    /// <summary>
    /// Deletes a delivery by Id.
    /// </summary>
    /// <param name="id">The Id of the delivery to delete</param>
    /// <exception cref="KeyNotFoundException">Thrown if the list is null or the delivery is not found</exception>
    public void Delete(int id)
    {
        // If the list is null, throw an exception
        if (DataSource.s_Deliveries == null)
            throw new DalDoesNotFoundException($"Delivery with Id {id} not found.");

        // Search for the delivery by Id and remove it
        for (int i = 0; i < DataSource.s_Deliveries.Count; i++)
        {
            if (DataSource.s_Deliveries[i].Id == id)
            {
                DataSource.s_Deliveries.RemoveAt(i);
                return;
            }
        }

        // If not found, throw an exception
        throw new DalDoesNotFoundException($"Delivery with Id {id} not found.");
    }

    /// <summary>
    /// Deletes all deliveries from the DataSource.
    /// </summary>
    public void DeleteAll()
    {
        // Clear the list if it exists
        if (DataSource.s_Deliveries != null)
            DataSource.s_Deliveries.Clear();
    }

    /// <summary>
    /// Reads and returns a delivery by Id.
    /// </summary>
    /// <param name="id">The Id of the delivery to read</param>
    /// <returns>The delivery if found; otherwise, null</returns>
    public Delivery? Read(int id)
    {
        return DataSource.s_Deliveries?.FirstOrDefault(delivery => delivery.Id == id);
    }
    public Delivery? Read(Func<Delivery, bool> filter)
    {
        if (DataSource.s_Deliveries == null)
            return null;

        return DataSource.s_Deliveries.FirstOrDefault(filter);
    }
    /// <summary>
    /// Returns a list of all deliveries.
    /// </summary>
    /// <returns>A new list containing all deliveries, or an empty list if none exist</returns>
    public IEnumerable<Delivery> ReadAll(Func<Delivery, bool>? filter = null)
    => filter != null
            ? from item in DataSource.s_Deliveries
              where filter(item)
              select item
            : from item in DataSource.s_Deliveries
              select item;

    /// <summary>
    /// Updates an existing delivery in the DataSource.
    /// </summary>
    /// <param name="item">The delivery object with updated information</param>
    /// <exception cref="KeyNotFoundException">Thrown if the delivery is not found in the list</exception>
    public void Update(Delivery item)
    {
        if (DataSource.s_Deliveries == null)
            throw new DalDoesNotFoundException($"Delivery with Id {item.Id} not found.");

        // Find the delivery by Id and update it
        for (int i = 0; i < DataSource.s_Deliveries.Count; i++)
        {
            if (DataSource.s_Deliveries[i].Id == item.Id)
            {
                DataSource.s_Deliveries[i] = item;
                return;
            }
        }

        // If not found, throw an exception
        throw new DalDoesNotFoundException($"Delivery with Id {item.Id} not found.");
    }
}
