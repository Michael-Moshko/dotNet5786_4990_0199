namespace Dal;
using DalApi;
using DO;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

/// <summary>
/// Implementation of the ICourier interface for managing couriers in the data access layer.
/// This class provides CRUD (Create, Read, Update, Delete) operations for courier entities
/// using a static list as the data store.
/// </summary>
/// <remarks>
/// This implementation maintains couriers in memory using DataSource.s_Couriers static list.
/// All operations check for null references and handle edge cases appropriately.
/// </remarks>
internal class CourierImplementation : ICourier
{
    /// <summary>
    /// Creates a new courier entry in the data store.
    /// </summary>
    /// <param name="item">The courier object to add to the data store.</param>
    /// <exception cref="DuplicateWaitObjectException">
    /// Thrown when attempting to create a courier with an ID that already exists in the system.
    /// </exception>
    /// <remarks>
    /// The method first checks if a courier with the same ID exists to prevent duplicates.
    /// If the courier is unique, it is added to the static list.
    /// </remarks>
    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
    public void Create(Courier item)
    {
        if (Read(item.Id) != null)
            throw new DalAlreadyExistsException($"Courier with Id {item.Id} already exists.");
        DataSource.s_Couriers?.Add(item);
    }

    /// <summary>
    /// Deletes a courier from the data store by their ID.
    /// </summary>
    /// <param name="id">The unique identifier of the courier to delete.</param>
    /// <exception cref="KeyNotFoundException">
    /// Thrown when either the courier list is null or when no courier with the specified ID is found.
    /// </exception>
    /// <remarks>
    /// The method performs a linear search through the list to find and remove the courier.
    /// If the courier is not found, an exception is thrown.
    /// </remarks>
    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
    public void Delete(int id)
    {
        if (DataSource.s_Couriers == null)
            throw new DalDoesNotFoundException($"Courier with Id {id} not found.");

        for (int i = 0; i < DataSource.s_Couriers.Count; i++)
        {
            if (DataSource.s_Couriers[i].Id == id)
            {
                DataSource.s_Couriers.RemoveAt(i);
                return;
            }
        }

        // If not found, throw an exception
        throw new DalDoesNotFoundException($"Courier with Id {id} not found.");
    }

    /// <summary>
    /// Removes all couriers from the data store.
    /// </summary>
    /// <remarks>
    /// This operation is safe to call even if the courier list is null.
    /// </remarks>
    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
    public void DeleteAll()
    {
        DataSource.s_Couriers?.Clear();
    }

    /// <summary>
    /// Retrieves a courier by their unique identifier.
    /// </summary>
    /// <param name="id">The ID of the courier to retrieve.</param>
    /// <returns>
    /// The courier object if found; null if either the list is null or no courier matches the ID.
    /// </returns>
    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
    public Courier? Read(int id)
    {
        return DataSource.s_Couriers?
            .FirstOrDefault(courier => courier.Id == id);
    }

    /// <summary>
    /// Retrieves the first courier that matches the specified filter condition.
    /// </summary>
    /// <param name="filter">A predicate function to filter couriers.</param>
    /// <returns>
    /// The first courier that matches the filter condition; null if no match is found or if the list is null.
    /// </returns>
    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
    public Courier? Read(Func<Courier, bool> filter)
    {
        if (DataSource.s_Couriers == null)
            return null;

        return DataSource.s_Couriers.FirstOrDefault(filter);
    }

    /// <summary>
    /// Retrieves all couriers that match an optional filter condition.
    /// </summary>
    /// <param name="filter">An optional predicate function to filter couriers.</param>
    /// <returns>
    /// An enumerable collection of couriers that match the filter condition.
    /// If no filter is provided, returns all couriers.
    /// </returns>
    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
    public IEnumerable<Courier> ReadAll(Func<Courier, bool>? filter = null)
    => filter != null
            ? from item in DataSource.s_Couriers
              where filter(item)
              select item
            : from item in DataSource.s_Couriers
              select item;

    /// <summary>
    /// Updates an existing courier's information in the data store.
    /// </summary>
    /// <param name="item">The courier object containing updated information.</param>
    /// <exception cref="KeyNotFoundException">
    /// Thrown when either the courier list is null or when no courier with the specified ID exists.
    /// </exception>
    /// <remarks>
    /// The method performs a linear search to find the courier by ID and updates all their information.
    /// </remarks>
    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
    public void Update(Courier item)
    {
        if (DataSource.s_Couriers == null)
            throw new DalDoesNotFoundException($"Courier with Id {item.Id} not found.");

        for (int i = 0; i < DataSource.s_Couriers.Count; i++)
        {
            if (DataSource.s_Couriers[i].Id == item.Id)
            {
                DataSource.s_Couriers[i] = item;
                return;
            }
        }

        // If not found, throw an exception
        throw new DalDoesNotFoundException($"Courier with Id {item.Id} not found.");
    }
}
