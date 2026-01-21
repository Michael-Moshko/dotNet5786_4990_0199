namespace Dal;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Xml.Linq;
using DalApi;
using DO;

//I used copilot for the readAll and create methods

/// <summary>
/// Implementation of IDelivery interface for XML-based delivery data persistence.
/// Provides CRUD operations for Delivery entities using XML serialization and XElement parsing.
/// </summary>
internal class DeliveryImplementation : IDelivery
{
    /// <summary>
    /// Creates a new delivery record in the XML data store.
    /// </summary>
    /// <param name="item">The delivery entity to create</param>
    /// <exception cref="DalAlreadyExistsException">Thrown when a delivery with the same ID already exists</exception>
    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
    public void Create(Delivery item)
    {
        // Auto-generate ID if it's 0
        if (item.Id == 0)
        {
            item = item with { Id = Config.NextDeliveryId };
        }

        List<Delivery> deliveries = XMLTools.LoadListFromXMLSerializer<Delivery>(Config.s_deliveries_xml);
        if (deliveries.Exists(it => it.Id == item.Id))
            throw new DalAlreadyExistsException($"Delivery with ID={item.Id} already exists");
        deliveries.Add(item);
        XMLTools.SaveListToXMLSerializer(deliveries, Config.s_deliveries_xml);
    }

    /// <summary>
    /// Deletes a delivery record by its unique identifier.
    /// </summary>
    /// <param name="id">The ID of the delivery to delete</param>
    /// <exception cref="DalDoesNotFoundException">Thrown when no delivery with the specified ID exists</exception>
    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
    public void Delete(int id)
    {
        List<Delivery> deliveries = XMLTools.LoadListFromXMLSerializer<Delivery>(Config.s_deliveries_xml);
        if (deliveries.RemoveAll(it => it.Id == id) == 0)
            throw new DalDoesNotFoundException($"Delivery with ID={id} does Not exist");
        XMLTools.SaveListToXMLSerializer(deliveries, Config.s_deliveries_xml);
    }

    /// <summary>
    /// Deletes all delivery records from the XML data store.
    /// </summary>
    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
    public void DeleteAll()
    {
        XMLTools.SaveListToXMLSerializer(new List<Delivery>(), Config.s_deliveries_xml);
    }

    /// <summary>
    /// Retrieves a delivery record by its unique identifier.
    /// </summary>
    /// <param name="id">The ID of the delivery to retrieve</param>
    /// <returns>The delivery entity if found; otherwise null</returns>
    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
    public Delivery? Read(int id)
    {
        List<Delivery> deliveries = XMLTools.LoadListFromXMLSerializer<Delivery>(Config.s_deliveries_xml);
        return deliveries.FirstOrDefault(d => d.Id == id);
    }

    /// <summary>
    /// Retrieves the first delivery record that matches the specified filter condition.
    /// </summary>
    /// <param name="filter">A predicate to filter deliveries</param>
    /// <returns>The first matching delivery entity if found; otherwise null</returns>
    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
    public Delivery? Read(Func<Delivery, bool> filter)
    {
        List<Delivery> deliveries = XMLTools.LoadListFromXMLSerializer<Delivery>(Config.s_deliveries_xml);
        return deliveries.FirstOrDefault(filter);
    }

    /// <summary>
    /// Retrieves all delivery records that match an optional filter condition.
    /// </summary>
    /// <param name="filter">Optional predicate to filter deliveries. If null, returns all deliveries</param>
    /// <returns>An enumerable collection of matching delivery entities</returns>
    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
    public IEnumerable<Delivery> ReadAll(Func<Delivery, bool>? filter = null)
    {
        List<Delivery> deliveries = XMLTools.LoadListFromXMLSerializer<Delivery>(Config.s_deliveries_xml);
        return filter != null ? deliveries.Where(filter) : deliveries;
    }

    /// <summary>
    /// Updates an existing delivery record in the XML data store.
    /// </summary>
    /// <param name="item">The delivery entity with updated values</param>
    /// <exception cref="DalDoesNotFoundException">Thrown when no delivery with the specified ID exists</exception>
    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
    public void Update(Delivery item)
    {
        List<Delivery> deliveries = XMLTools.LoadListFromXMLSerializer<Delivery>(Config.s_deliveries_xml);
        if (deliveries.RemoveAll(it => it.Id == item.Id) == 0)
            throw new DalDoesNotFoundException($"Delivery with ID={item.Id} does Not exist");
        deliveries.Add(item);
        XMLTools.SaveListToXMLSerializer(deliveries, Config.s_deliveries_xml);
    }

    /// <summary>
    /// Converts an XElement to a Delivery entity by parsing all delivery properties.
    /// </summary>
    /// <param name="s">The XElement containing delivery data</param>
    /// <returns>A fully populated Delivery entity</returns>
    /// <exception cref="FormatExceptions">Thrown when the ID cannot be converted</exception>
    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
    static Delivery getDelivery(XElement s)
    {
        return new DO.Delivery()
        {
            Id = s.ToIntNullable("Id") ?? throw new FormatExceptions("can't convert id"),
            OrderId = s.ToIntNullable("OrderId") ?? 0,
            CourierId = s.ToIntNullable("CourierId") ?? 0,
            shippingType = s.ToEnumNullable<VehicleType>("shippingType") ?? VehicleType.Bike,
            StartDeliveryTime = s.ToDateTimeNullable("StartDeliveryTime") ?? DateTime.MinValue,
            EndDeliveryTime = s.ToDateTimeNullable("EndDeliveryTime"),
            DelvieryDistance = s.ToDoubleNullable("DelvieryDistance"),
            Status = s.ToEnumNullable<OrderStatus>("Status") ?? OrderStatus.DeliveryFailed
        };
    }
}
