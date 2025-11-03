namespace Dal;
using DalApi;
using DO;
using System.Collections.Generic;

public class CourierImplementation : ICourier
{
    public void Create(Courier item)
    {     
        if (Read(item.Id) != null)
            throw new DuplicateWaitObjectException($"Courier with Id {item.Id} already exists.");
        if (DataSource.s_Couriers != null)
            DataSource.s_Couriers.Add(item);
    }
    
    public void Delete(int id)
    {
        if (DataSource.s_Couriers == null)
            throw new KeyNotFoundException($"Courier with Id {id} not found.");
        for (int i = 0; i < DataSource.s_Couriers.Count; i++)
        {
            if (DataSource.s_Couriers[i].Id == id)
            {
                DataSource.s_Couriers.RemoveAt(i);
                return;
            }
        }
        throw new KeyNotFoundException($"Courier with Id {id} not found.");
    }

    public void DeleteAll()
    {
        if (DataSource.s_Couriers != null)
            DataSource.s_Couriers.Clear();
    }

    public Courier? Read(int id)
    {
        if (DataSource.s_Couriers == null)
            return null;

        foreach (DO.Courier courier in DataSource.s_Couriers)
        {
            if (courier.Id == id)
            {
                return courier;
            }
        }
        return null; 
    }

    public List<Courier> ReadAll()
    {
        if (DataSource.s_Couriers == null)
            return new List<DO.Courier>();
        return new List<DO.Courier>(DataSource.s_Couriers!);
    }

    public void Update(Courier item)
    {
        if (DataSource.s_Couriers == null)
            throw new KeyNotFoundException($"Courier with Id {item.Id} not found.");
        for (int i = 0; i < DataSource.s_Couriers.Count; i++)
        {
            if (DataSource.s_Couriers[i].Id == item.Id)
            {
                DataSource.s_Couriers[i] = item;
                return;
            }
        }
        throw new KeyNotFoundException($"Courier with Id {item.Id} not found.");
    }
}
