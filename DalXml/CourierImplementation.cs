namespace Dal;
using DalApi;
using DO;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Xml.Linq;

///  <summary>
/// Implementation of courier data access operations using XML serialization.
/// </summary>
internal class CourierImplementation : ICourier
{
    /// <summary>
    /// Creates a new courier in the XML data store.
    /// </summary>
    /// <param name="item">The courier entity to create</param>
    /// <exception cref="DalAlreadyExistsException">Thrown when a courier with the same ID already exists</exception>
    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
    public void Create(Courier item)
    {
        List<Courier> Couriers = XMLTools.LoadListFromXMLSerializer<Courier>(Config.s_couriers_xml);
        if (Couriers.Exists(it => it.Id == item.Id))
            throw new DalAlreadyExistsException($"Courier with ID={item.Id} already exists");
        Couriers.Add(item);
        XMLTools.SaveListToXMLSerializer(Couriers, Config.s_couriers_xml);
    }

    /// <summary>
    /// Deletes a courier by ID from the XML data store.
    /// </summary>
    /// <param name="id">The unique identifier of the courier to delete</param>
    /// <exception cref="DalDoesNotFoundException">Thrown when the courier with specified ID does not exist</exception>
    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
    public void Delete(int id)
    {
        List<Courier> Couriers = XMLTools.LoadListFromXMLSerializer<Courier>(Config.s_couriers_xml);
        if (Couriers.RemoveAll(it => it.Id == id) == 0)
            throw new DalDoesNotFoundException($"Course with ID={id} does Not exist");
        XMLTools.SaveListToXMLSerializer(Couriers, Config.s_couriers_xml);
    }

    /// <summary>
    /// Deletes all couriers from the XML data store.
    /// </summary>
    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
    public void DeleteAll()
    {
        XMLTools.SaveListToXMLSerializer(new List<Courier>(), Config.s_couriers_xml);
    }

    /// <summary>
    /// Retrieves a courier by ID from the XML data store.
    /// </summary>
    /// <param name="id">The unique identifier of the courier</param>
    /// <returns>The courier if found; null otherwise</returns>
    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
    public Courier? Read(int id)
    {
        XElement? courierElem =
        XMLTools.LoadListFromXMLElement(Config.s_couriers_xml).Elements().FirstOrDefault(cr => (int?)cr.Element("Id") == id);
        return courierElem is null ? null : getCourier(courierElem);
    }

    /// <summary>
    /// Retrieves the first courier that matches the specified filter condition.
    /// </summary>
    /// <param name="filter">A predicate to filter couriers</param>
    /// <returns>The first matching courier if found; null otherwise</returns>
    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
    public Courier? Read(Func<Courier, bool> filter)
    {
        return XMLTools.LoadListFromXMLElement(Config.s_couriers_xml).Elements()
            .Select(s => getCourier(s)).FirstOrDefault(filter);
    }

    /// <summary>
    /// Retrieves all couriers that match an optional filter condition.
    /// </summary>
    /// <param name="filter">Optional predicate to filter couriers. If null, returns all couriers</param>
    /// <returns>An enumerable collection of matching couriers</returns>
    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
    public IEnumerable<Courier> ReadAll(Func<Courier, bool>? filter = null)
    {
        return XMLTools.LoadListFromXMLElement(Config.s_couriers_xml).Elements()
            .Select(s => getCourier(s))
            .Where(courier => filter == null || filter(courier));
    }

    /// <summary>
    /// Updates an existing courier in the XML data store.
    /// </summary>
    /// <param name="item">The courier entity with updated values</param>
    /// <exception cref="DalDoesNotFoundException">Thrown when the courier with specified ID does not exist</exception>
    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
    public void Update(Courier item)
    {
        List<Courier> Courses = XMLTools.LoadListFromXMLSerializer<Courier>(Config.s_couriers_xml);
        if (Courses.RemoveAll(it => it.Id == item.Id) == 0)
            throw new DalDoesNotFoundException($"Course with ID={item.Id} does Not exist");
        Courses.Add(item);
        XMLTools.SaveListToXMLSerializer(Courses, Config.s_couriers_xml);
    }

    /// <summary>
    /// Converts an XML element to a Courier object.
    /// </summary>
    /// <param name="s">The XML element representing a courier</param>
    /// <returns>A Courier object populated from the XML element</returns>
    /// <exception cref="FormatExceptions">Thrown when the ID cannot be converted</exception>
    [MethodImpl(MethodImplOptions.Synchronized)] //stage 7
    static Courier getCourier(XElement s)
    {
        return new DO.Courier()
        {
            Id = s.ToIntNullable("Id") ?? throw new FormatExceptions("can't convert id"),
            Password = (string?)s.Element("Password") ?? "",
            FullName = (string?)s.Element("FullName") ?? "",
            PhoneNumber = (string?)s.Element("PhoneNumber") ?? "",
            Email = (string?)s.Element("Email") ?? "",
            CourierType = s.ToEnumNullable<VehicleType>("CourierType") ?? VehicleType.Bike,
            StartWorkTime = s.ToDateTimeNullable("StartWorkTime") ?? DateTime.MinValue,
            MaxDistance = (double?)s.Element("MaxDistance"),
            IsActive = (bool?)s.Element("IsActive") ?? false
        }; 
    }
}
