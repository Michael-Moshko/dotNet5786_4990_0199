namespace Dal;
using DalApi;
using DO;
using System.Collections.Generic;

public class OrderImplementation : IOrder
{
    public void Create(Order item)
    {
        if (Read(item.Id) != null)
            throw new DuplicateWaitObjectException($"Order with Id {item.Id} already exists.");
        if (DataSource.s_Orders != null)
            DataSource.s_Orders.Add(item);
    }

    public void Delete(int id)
    {
        if (DataSource.s_Orders == null)
            throw new KeyNotFoundException($"Order with Id {id} not found.");
        for (int i = 0; i < DataSource.s_Orders.Count; i++)
        {
            if (DataSource.s_Orders[i].Id == id)
            {
                DataSource.s_Orders.RemoveAt(i);
                return;
            }
        }
        throw new KeyNotFoundException($"Order with Id {id} not found.");
    }

    public void DeleteAll()
    {
        if (DataSource.s_Orders != null)
            DataSource.s_Orders.Clear();
    }

    public Order? Read(int id)
    {
        if (DataSource.s_Orders == null)
            return null;

        foreach (DO.Order Order in DataSource.s_Orders)
        {
            if (Order.Id == id)
            {
                return Order;
            }
        }
        return null;
    }

    public List<Order> ReadAll()
    {
        if (DataSource.s_Orders == null)
            return new List<DO.Order>();
        return new List<DO.Order>(DataSource.s_Orders!);
    }

    public void Update(Order item)
    {
        if (DataSource.s_Orders == null)
            throw new KeyNotFoundException($"Order with Id {item.Id} not found.");
        for (int i = 0; i < DataSource.s_Orders.Count; i++)
        {
            if (DataSource.s_Orders[i].Id == item.Id)
            {
                DataSource.s_Orders[i] = item;
                return;
            }
        }
        throw new KeyNotFoundException($"Order with Id {item.Id} not found.");
    }
}

