namespace Dal;
using DalApi;
using DO;
using System.Collections.Generic;

/// <summary>
/// Implementation of the IDelivery interface that manages delivery data in a list-based storage.
/// Provides CRUD operations for Delivery entities.
/// </summary>
public class DeliveryImplementation : IDelivery
{
    /// <summary>
    /// Creates a new delivery record in the data store.
    /// </summary>
    /// <param name="item">The delivery object to be created.</param>
    /// <exception cref="DuplicateWaitObjectException">Thrown when a delivery with the same ID already exists.</exception>
    public void Create(Delivery item)
    {
        if (Read(item.Id) != null)
            throw new DuplicateWaitObjectException($"Delivery with Id {item.Id} already exists.");
        if (DataSource.s_Deliveries != null)
            DataSource.s_Deliveries.Add(item);
    }

    /// <summary>
    /// Deletes a delivery record by its ID.
    /// </summary>
    /// <param name="id">The ID of the delivery to delete.</param>
    /// <exception cref="KeyNotFoundException">Thrown when the delivery with specified ID is not found.</exception>
    public void Delete(int id)
    {
        if (DataSource.s_Deliveries == null)
            throw new KeyNotFoundException($"Delivery with Id {id} not found.");
        for (int i = 0; i < DataSource.s_Deliveries.Count; i++)
        {
            if (DataSource.s_Deliveries[i].Id == id)
            {
                DataSource.s_Deliveries.RemoveAt(i);
                return;
            }
        }
        throw new KeyNotFoundException($"Delivery with Id {id} not found.");
    }

    /// <summary>
    /// Removes all delivery records from the data store.
    /// </summary>
    public void DeleteAll()
    {
        if (DataSource.s_Deliveries != null)
            DataSource.s_Deliveries.Clear();
    }

    /// <summary>
    /// Retrieves a delivery record by its ID.
    /// </summary>
    /// <param name="id">The ID of the delivery to retrieve.</param>
    /// <returns>The delivery object if found; null otherwise.</returns>
    public Delivery? Read(int id)
    {
        if (DataSource.s_Deliveries == null)
            return null;

        foreach (DO.Delivery Delivery in DataSource.s_Deliveries)
        {
            if (Delivery.Id == id)
            {
                return Delivery;
            }
        }
        return null;
    }

    /// <summary>
    /// Retrieves all delivery records from the data store.
    /// </summary>
    /// <returns>A list containing all delivery records, or an empty list if no records exist.</returns>
    public List<Delivery> ReadAll()
    {
        if (DataSource.s_Deliveries == null)
            return new List<DO.Delivery>();
        return new List<DO.Delivery>(DataSource.s_Deliveries!);
    }

    /// <summary>
    /// Updates an existing delivery record.
    /// </summary>
    /// <param name="item">The delivery object with updated information.</param>
    /// <exception cref="KeyNotFoundException">Thrown when the delivery to update is not found.</exception>
    public void Update(Delivery item)
    {
        if (DataSource.s_Deliveries == null)
            throw new KeyNotFoundException($"Delivery with Id {item.Id} not found.");
        for (int i = 0; i < DataSource.s_Deliveries.Count; i++)
        {
            if (DataSource.s_Deliveries[i].Id == item.Id)
            {
                DataSource.s_Deliveries[i] = item;
                return;
            }
        }
        throw new KeyNotFoundException($"Delivery with Id {item.Id} not found.");
    }
}

