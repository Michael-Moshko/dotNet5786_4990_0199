namespace Dal;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using DalApi;
using DO;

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
    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
    public void Create(Delivery item)
    {
        // Auto-generate ID if it's 0
        if (item.Id == 0)
        {
            item = item with { Id = Config.NextDeliveryId };
        }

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
    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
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
    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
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
    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
    public Delivery? Read(int id)
    {
        return DataSource.s_Deliveries?.FirstOrDefault(delivery => delivery.Id == id);
    }

    /// <summary>
    /// Reads and returns a delivery that matches the specified filter condition.
    /// </summary>
    /// <param name="filter">A function that defines the filter criteria</param>
    /// <returns>The first delivery that matches the filter; otherwise, null</returns>
    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
    public Delivery? Read(Func<Delivery, bool> filter)
    {
        if (DataSource.s_Deliveries == null)
            return null;

        return DataSource.s_Deliveries.FirstOrDefault(filter);
    }

    /// <summary>
    /// Returns a filtered list of all deliveries.
    /// </summary>
    /// <param name="filter">Optional predicate to filter the deliveries. If null, returns all deliveries.</param>
    /// <returns>An enumerable collection of deliveries that match the filter condition</returns>
    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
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
    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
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
