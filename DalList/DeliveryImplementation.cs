namespace Dal;
using DalApi;
using DO;
using System.Collections.Generic;

public class DeliveryImplementation : IDelivery
{
    public void Create(Delivery item)
    {
        if (Read(item.Id) != null)
            throw new DuplicateWaitObjectException($"Delivery with Id {item.Id} already exists.");
        if (DataSource.s_Deliveries != null)
            DataSource.s_Deliveries.Add(item);
    }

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

    public void DeleteAll()
    {
        if (DataSource.s_Deliveries != null)
            DataSource.s_Deliveries.Clear();
    }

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

    public List<Delivery> ReadAll()
    {
        if (DataSource.s_Deliveries == null)
            return new List<DO.Delivery>();
        return new List<DO.Delivery>(DataSource.s_Deliveries!);
    }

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

