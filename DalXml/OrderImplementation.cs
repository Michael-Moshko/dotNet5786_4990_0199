namespace Dal;
using DalApi;
using DO;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Xml.Linq;

//I used copilot for the readAll and create methods

/// <summary>
/// Data access layer implementation for Order entities using XML storage.
/// Provides CRUD operations with XML serialization and XElement-based querying.
/// </summary>
internal class OrderImplementation : IOrder
{
    /// <summary>
    /// Creates a new order in the XML storage.
    /// </summary>
    /// <param name="item">The order to create.</param>
    /// <exception cref="DalAlreadyExistsException">Thrown when an order with the same ID already exists.</exception>
    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
    public void Create(Order item)
    {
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
                Weight = item.Weight,
                WalkDistanceKm = item.WalkDistanceKm,
                DriveDistanceKm = item.DriveDistanceKm
            };
        
        List<Order> Orders = XMLTools.LoadListFromXMLSerializer<Order>(Config.s_orders_xml);
        if (Orders.Exists(it => it.Id == newOrder.Id))
            throw new DalAlreadyExistsException($"Order with ID={newOrder.Id} already exists");
        Orders.Add(newOrder);
        XMLTools.SaveListToXMLSerializer(Orders, Config.s_orders_xml);
    }

    /// <summary>
    /// Deletes an order by its ID from the XML storage.
    /// </summary>
    /// <param name="id">The ID of the order to delete.</param>
    /// <exception cref="DalDoesNotFoundException">Thrown when the order with the specified ID does not exist.</exception>
    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
    public void Delete(int id)
    {
        List<Order> Orders = XMLTools.LoadListFromXMLSerializer<Order>(Config.s_orders_xml);
        if (Orders.RemoveAll(it => it.Id == id) == 0)
            throw new DalDoesNotFoundException($"Order with ID={id} does Not exist");
        XMLTools.SaveListToXMLSerializer(Orders, Config.s_orders_xml);
    }

    /// <summary>
    /// Deletes all orders from the XML storage.
    /// </summary>
    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
    public void DeleteAll()
    {
        XMLTools.SaveListToXMLSerializer(new List<Order>(), Config.s_orders_xml);
    }

    /// <summary>
    /// Reads an order by its ID using XElement-based querying.
    /// </summary>
    /// <param name="id">The ID of the order to retrieve.</param>
    /// <returns>The order if found; otherwise, null.</returns>
    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
    public Order? Read(int id)
    {
        XElement? orderElem =
        XMLTools.LoadListFromXMLElement(Config.s_orders_xml).Elements().FirstOrDefault(or => (int?)or.Element("Id") == id);
        return orderElem is null ? null : getOrder(orderElem);
    }

    /// <summary>
    /// Reads the first order that matches the specified filter using XElement-based querying.
    /// </summary>
    /// <param name="filter">The filter predicate to apply.</param>
    /// <returns>The first matching order if found; otherwise, null.</returns>
    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
    public Order? Read(Func<Order, bool> filter)
    {
        return XMLTools.LoadListFromXMLElement(Config.s_orders_xml).Elements()
            .Select(s => getOrder(s)).FirstOrDefault(filter);
    }

    /// <summary>
    /// Reads all orders, optionally filtered by the specified predicate.
    /// </summary>
    /// <param name="filter">Optional filter predicate. If null, returns all orders.</param>
    /// <returns>An enumerable collection of orders matching the filter.</returns>
    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
    public IEnumerable<Order> ReadAll(Func<Order, bool>? filter = null)
    {
        return XMLTools.LoadListFromXMLElement(Config.s_orders_xml).Elements()
            .Select(s => getOrder(s))
            .Where(order => filter == null || filter(order));
    }

    /// <summary>
    /// Updates an existing order in the XML storage.
    /// </summary>
    /// <param name="item">The order with updated values.</param>
    /// <exception cref="DalDoesNotFoundException">Thrown when the order with the specified ID does not exist.</exception>
    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
    public void Update(Order item)
    {
        List<Order> Orders = XMLTools.LoadListFromXMLSerializer<Order>(Config.s_orders_xml);
        if (Orders.RemoveAll(it => it.Id == item.Id) == 0)
            throw new DalDoesNotFoundException($"Order with ID={item.Id} does Not exist");
        Orders.Add(item);
        XMLTools.SaveListToXMLSerializer(Orders, Config.s_orders_xml);
    }

    /// <summary>
    /// Converts an XElement to an Order object by parsing its child elements.
    /// </summary>
    /// <param name="s">The XElement representing an order.</param>
    /// <returns>The parsed Order object.</returns>
    /// <exception cref="FormatExceptions">Thrown when the ID element cannot be converted.</exception>
    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
    static Order getOrder(XElement s)
    {
        return new DO.Order()
        {
            Id = s.ToIntNullable("Id") ?? throw new FormatExceptions("can't convert id"),
            OrderTime = s.ToDateTimeNullable("OrderTime") ?? DateTime.MinValue,
            Latitude = (double?)s.Element("Latitude") ?? 0,
            Longitude = (double?)s.Element("Longitude") ?? 0,
            Address = (string?)s.Element("Address") ?? "",
            Description = (string?)s.Element("Description"),
            OrderType = s.ToEnumNullable<OrderType>("OrderType") ?? OrderType.Pots,
            CustomerPhone = (string?)s.Element("CustomerPhone") ?? "",
            CustomerName = (string?)s.Element("CustomerName") ?? "",
            IsBreakable = (bool?)s.Element("IsBreakable") ?? false,
            Weight = (double?)s.Element("Weight") ?? 0,
            WalkDistanceKm = s.ToDoubleNullable("WalkDistanceKm"),
            DriveDistanceKm = s.ToDoubleNullable("DriveDistanceKm")
        };
    }
}
