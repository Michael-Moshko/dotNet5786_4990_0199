namespace Dal;
using DalApi;
using DO;
using System.Collections.Generic;

///--- I give copilot the insturctors to complete the code below --- 
/// <summary>
/// Implementation of the ICourier interface for managing couriers.
/// Provides CRUD operations (Create, Read, Update, Delete) on a static list of couriers.
/// </summary>
internal class CourierImplementation : ICourier
{
    /// <summary>
    /// Adds a new courier to the DataSource.
    /// Checks if a courier with the same Id already exists to prevent duplicates.
    /// </summary>
    /// <param name="item">The new courier to add</param>
    /// <exception cref="DuplicateWaitObjectException">Thrown if a courier with the same Id already exists</exception>
    public void Create(Courier item)
    {
        // If a courier with the same Id exists, throw an exception
        if (Read(item.Id) != null)
            throw new DuplicateWaitObjectException($"Courier with Id {item.Id} already exists.");

        // Add the courier to the list if it exists
        if (DataSource.s_Couriers != null)
            DataSource.s_Couriers.Add(item);
    }

    /// <summary>
    /// Deletes a courier by Id.
    /// </summary>
    /// <param name="id">The Id of the courier to delete</param>
    /// <exception cref="KeyNotFoundException">Thrown if the list is null or the courier is not found</exception>
    public void Delete(int id)
    {
        // If the list is null, throw an exception
        if (DataSource.s_Couriers == null)
            throw new KeyNotFoundException($"Courier with Id {id} not found.");

        // Search for the courier by Id and remove it
        for (int i = 0; i < DataSource.s_Couriers.Count; i++)
        {
            if (DataSource.s_Couriers[i].Id == id)
            {
                DataSource.s_Couriers.RemoveAt(i);
                return;
            }
        }

        // If not found, throw an exception
        throw new KeyNotFoundException($"Courier with Id {id} not found.");
    }

    /// <summary>
    /// Deletes all couriers from the DataSource.
    /// </summary>
    public void DeleteAll()
    {
        // Clear the list if it exists
        if (DataSource.s_Couriers != null)
            DataSource.s_Couriers.Clear();
    }

    /// <summary>
    /// Reads and returns a courier by Id.
    /// </summary>
    /// <param name="id">The Id of the courier to read</param>
    /// <returns>The courier if found; otherwise, null</returns>
    public Courier? Read(int id)
    {
        if (DataSource.s_Couriers == null)
            return null;

        // Search the list for the courier with the specified Id
        foreach (DO.Courier courier in DataSource.s_Couriers)
        {
            if (courier.Id == id)
            {
                return courier;
            }
        }

        // Return null if not found
        return null;
    }

    /// <summary>
    /// Returns a list of all couriers.
    /// </summary>
    /// <returns>A new list containing all couriers, or an empty list if none exist</returns>
    public List<Courier> ReadAll()
    {
        if (DataSource.s_Couriers == null)
            return new List<DO.Courier>();

        // Return a copy of the list to prevent external modifications
        return new List<DO.Courier>(DataSource.s_Couriers!);
    }

    /// <summary>
    /// Updates an existing courier in the DataSource.
    /// </summary>
    /// <param name="item">The courier object with updated information</param>
    /// <exception cref="KeyNotFoundException">Thrown if the courier is not found in the list</exception>
    public void Update(Courier item)
    {
        if (DataSource.s_Couriers == null)
            throw new KeyNotFoundException($"Courier with Id {item.Id} not found.");

        // Find the courier by Id and update it
        for (int i = 0; i < DataSource.s_Couriers.Count; i++)
        {
            if (DataSource.s_Couriers[i].Id == item.Id)
            {
                DataSource.s_Couriers[i] = item;
                return;
            }
        }

        // If not found, throw an exception
        throw new KeyNotFoundException($"Courier with Id {item.Id} not found.");
    }
}
