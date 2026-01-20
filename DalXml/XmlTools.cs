namespace Dal;

using DO;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Serialization;

/// <summary>
/// Provides static utility methods for XML file operations including serialization, 
/// element-based manipulation, and configuration value management.
/// </summary>
static class XMLTools
{
    /// <summary>
    /// The base directory path where XML files are stored.
    /// </summary>
    const string s_xmlDir = @"..\xml\";
    /// <summary>
    /// Static constructor that ensures the XML directory exists.
    /// </summary>
    static XMLTools()
    {
        if (!Directory.Exists(s_xmlDir))
            Directory.CreateDirectory(s_xmlDir);
    }

    #region SaveLoadWithXMLSerializer
    /// <summary>
    /// Serializes a generic list to an XML file using XmlSerializer.
    /// </summary>
    /// <typeparam name="The type of objects in the list. Must be a class.</typeparam>
    /// <param name="list">The list to serialize.</param>
    /// <param name="xmlFileName">The name of the XML file (without path).</param>
    /// <exception cref="DalXMLFileLoadCreateException">Thrown when file creation or serialization fails.</exception>
    public static void SaveListToXMLSerializer<T>(List<T> list, string xmlFileName) where T : class
    {
        string xmlFilePath = s_xmlDir + xmlFileName;

        try
        {
            using FileStream file = new(xmlFilePath, FileMode.Create, FileAccess.Write, FileShare.None);
            new XmlSerializer(typeof(List<T>)).Serialize(file, list);
        }
        catch (Exception ex)
        {
            throw new DalXMLFileLoadCreateException($"fail to create xml file: {s_xmlDir + xmlFilePath}, {ex.Message}");
        }
    }
    
    /// <summary>
    /// Deserializes a generic list from an XML file using XmlSerializer.
    /// </summary>
    /// <typeparam name="T">The type of objects in the list. Must be a class.</typeparam>
    /// <param name="xmlFileName">The name of the XML file (without path).</param>
    /// <returns>The deserialized list, or an empty list if the file doesn't exist.</returns>
    /// <exception cref="DalXMLFileLoadCreateException">Thrown when file loading or deserialization fails.</exception>
    public static List<T> LoadListFromXMLSerializer<T>(string xmlFileName) where T : class
    {
        string xmlFilePath = s_xmlDir + xmlFileName;

        try
        {
            if (!File.Exists(xmlFilePath)) return new();
            using FileStream file = new(xmlFilePath, FileMode.Open);
            XmlSerializer x = new(typeof(List<T>));
            return x.Deserialize(file) as List<T> ?? new();
        }
        catch (Exception ex)
        {
            throw new DalXMLFileLoadCreateException($"fail to load xml file: {xmlFilePath}, {ex.Message}");
        }
    }
    #endregion

    #region SaveLoadWithXElement
    /// <summary>
    /// Saves an XElement to an XML file.
    /// </summary>
    /// <param name="rootElem">The root XElement to save.</param>
    /// <param name="xmlFileName">The name of the XML file (without path).</param>
    /// <exception cref="DalXMLFileLoadCreateException">Thrown when file creation fails.</exception>
    public static void SaveListToXMLElement(XElement rootElem, string xmlFileName)
    {
        string xmlFilePath = s_xmlDir + xmlFileName;

        try
        {
            rootElem.Save(xmlFilePath);
        }
        catch (Exception ex)
        {
            throw new DalXMLFileLoadCreateException($"fail to create xml file: {s_xmlDir + xmlFilePath}, {ex.Message}");
        }
    }
    
    /// <summary>
    /// Loads an XElement from an XML file. Creates a new file with an empty root element if it doesn't exist.
    /// </summary>
    /// <param name="xmlFileName">The name of the XML file (without path).</param>
    /// <returns>The loaded XElement, or a new XElement if the file doesn't exist.</returns>
    /// <exception cref="DalXMLFileLoadCreateException">Thrown when file loading fails.</exception>
    public static XElement LoadListFromXMLElement(string xmlFileName)
    {
        string xmlFilePath = s_xmlDir + xmlFileName;

        try
        {
            if (File.Exists(xmlFilePath))
                return XElement.Load(xmlFilePath);
            XElement rootElem = new(xmlFileName);
            rootElem.Save(xmlFilePath);
            return rootElem;
        }
        catch (Exception ex)
        {
            throw new DalXMLFileLoadCreateException($"fail to load xml file: {s_xmlDir + xmlFilePath}, {ex.Message}");
        }
    }
    #endregion

    #region XmlConfig
    /// <summary>
    /// Gets an integer value from a configuration XML file and increments it by 1.
    /// </summary>
    /// <param name="xmlFileName">The name of the XML configuration file.</param>
    /// <param name="elemName">The name of the element containing the integer value.</param>
    /// <returns>The current integer value before increment.</returns>
    /// <exception cref="FormatException">Thrown when the element value cannot be converted to an integer.</exception>
    public static int GetAndIncreaseConfigIntVal(string xmlFileName, string elemName)
    {
        XElement root = XMLTools.LoadListFromXMLElement(xmlFileName);
        int nextId = root.ToIntNullable(elemName) ?? throw new FormatException($"can't convert: {xmlFileName}, {elemName}");
        root.Element(elemName)?.SetValue((nextId + 1).ToString());
        XMLTools.SaveListToXMLElement(root, xmlFileName);
        return nextId;
    }

    /// <summary>
    /// Gets an integer value from a configuration XML file.
    /// </summary>
    /// <param name="xmlFileName">The name of the XML configuration file.</param>
    /// <param name="elemName">The name of the element containing the integer value.</param>
    /// <returns>The integer value, or 0 if not found or invalid.</returns>
    public static int GetConfigIntVal(string xmlFileName, string elemName)
    {
        XElement root = XMLTools.LoadListFromXMLElement(xmlFileName);
        return root.ToIntNullable(elemName) ?? 0;
    }

    /// <summary>
    /// Gets a DateTime value from a configuration XML file.
    /// </summary>
    /// <param name="xmlFileName">The name of the XML configuration file.</param>
    /// <param name="elemName">The name of the element containing the DateTime value.</param>
    /// <returns>The DateTime value, or DateTime.MinValue if not found or invalid.</returns>
    public static DateTime GetConfigDateVal(string xmlFileName, string elemName)
    {
        XElement root = XMLTools.LoadListFromXMLElement(xmlFileName);
        return root.ToDateTimeNullable(elemName) ?? DateTime.MinValue;
    }

    /// <summary>
    /// Gets a string value from a configuration XML file.
    /// </summary>
    /// <param name="xmlFileName">The name of the XML configuration file.</param>
    /// <param name="elemName">The name of the element containing the string value.</param>
    /// <returns>The string value, or null if not found.</returns>
    public static string? GetConfigStringVal(string xmlFileName, string elemName)
    {
        XElement root = XMLTools.LoadListFromXMLElement(xmlFileName);
        return (string?)root.Element(elemName);
    }

    /// <summary>
    /// Gets a double value from a configuration XML file.
    /// </summary>
    /// <param name="xmlFileName">The name of the XML configuration file.</param>
    /// <param name="elemName">The name of the element containing the double value.</param>
    /// <returns>The double value, or 0.0 if not found or invalid.</returns>
    public static double GetConfigDoubleVal(string xmlFileName, string elemName)
    {
        XElement root = XMLTools.LoadListFromXMLElement(xmlFileName);
        return root.ToDoubleNullable(elemName) ?? 0.0;
    }

    /// <summary>
    /// Gets a TimeSpan value from a configuration XML file.
    /// </summary>
    /// <param name="xmlFileName">The name of the XML configuration file.</param>
    /// <param name="elemName">The name of the element containing the TimeSpan value.</param>
    /// <returns>The TimeSpan value.</returns>
    /// <exception cref="FormatException">Thrown when the element value cannot be converted to a TimeSpan.</exception>
    public static TimeSpan GetConfigTimeSpanVal(string xmlFileName, string elemName)
    {
        XElement root = XMLTools.LoadListFromXMLElement(xmlFileName);
        TimeSpan ts = TimeSpan.Parse((string?)root.Element(elemName) ?? throw new FormatException($"can't convert: {xmlFileName}, {elemName}"));
        return ts;
    }
    
    /// <summary>
    /// Sets an integer value in a configuration XML file. Creates the element if it doesn't exist.
    /// </summary>
    /// <param name="xmlFileName">The name of the XML configuration file.</param>
    /// <param name="elemName">The name of the element to set.</param>
    /// <param name="elemVal">The integer value to set.</param>
    public static void SetConfigIntVal(string xmlFileName, string elemName, int elemVal)
    {
        XElement root = XMLTools.LoadListFromXMLElement(xmlFileName);
        // Create or set element
        var el = root.Element(elemName);
        if (el != null)
            el.SetValue((elemVal).ToString());
        else
            root.Add(new XElement(elemName, (elemVal).ToString()));
        XMLTools.SaveListToXMLElement(root, xmlFileName);
    }

    /// <summary>
    /// Sets a DateTime value in a configuration XML file. Creates the element if it doesn't exist.
    /// </summary>
    /// <param name="xmlFileName">The name of the XML configuration file.</param>
    /// <param name="elemName">The name of the element to set.</param>
    /// <param name="elemVal">The DateTime value to set.</param>
    public static void SetConfigDateVal(string xmlFileName, string elemName, DateTime elemVal)
    {
        XElement root = XMLTools.LoadListFromXMLElement(xmlFileName);
        var el = root.Element(elemName);
        if (el != null)
            el.SetValue((elemVal).ToString());
        else
            root.Add(new XElement(elemName, (elemVal).ToString()));
        XMLTools.SaveListToXMLElement(root, xmlFileName);
    }
    
    /// <summary>
    /// Sets a string value in a configuration XML file. Creates the element if it doesn't exist.
    /// </summary>
    /// <param name="xmlFileName">The name of the XML configuration file.</param>
    /// <param name="elemName">The name of the element to set.</param>
    /// <param name="elemVal">The string value to set, or null/empty string.</param>
    public static void SetConfigStringVal(string xmlFileName, string elemName, string? elemVal)
    {
        XElement root = XMLTools.LoadListFromXMLElement(xmlFileName);
        var el = root.Element(elemName);
        if (el != null)
            el.SetValue(elemVal ?? string.Empty);
        else
            root.Add(new XElement(elemName, elemVal ?? string.Empty));
        XMLTools.SaveListToXMLElement(root, xmlFileName);
    }
    
    /// <summary>
    /// Sets a double value in a configuration XML file. Creates the element if it doesn't exist.
    /// </summary>
    /// <param name="xmlFileName">The name of the XML configuration file.</param>
    /// <param name="elemName">The name of the element to set.</param>
    /// <param name="elemVal">The double value to set, or null.</param>
    public static void SetConfigDoubleVal(string xmlFileName, string elemName, double? elemVal)
    {
        XElement root = XMLTools.LoadListFromXMLElement(xmlFileName);
        var el = root.Element(elemName);
        if (el != null)
            el.SetValue(elemVal?.ToString() ?? string.Empty);
        else
            root.Add(new XElement(elemName, elemVal?.ToString() ?? string.Empty));
        XMLTools.SaveListToXMLElement(root, xmlFileName);
    }
    
    /// <summary>
    /// Sets a TimeSpan value in a configuration XML file. Creates the element if it doesn't exist.
    /// </summary>
    /// <param name="xmlFileName">The name of the XML configuration file.</param>
    /// <param name="elemName">The name of the element to set.</param>
    /// <param name="elemVal">The TimeSpan value to set.</param>
    public static void SetConfigTimeSpanVal(string xmlFileName, string elemName, TimeSpan elemVal)
    {
        XElement root = XMLTools.LoadListFromXMLElement(xmlFileName);
        var el = root.Element(elemName);
        if (el != null)
            el.SetValue((elemVal).ToString());
        else
            root.Add(new XElement(elemName, (elemVal).ToString()));
        XMLTools.SaveListToXMLElement(root, xmlFileName);
    }
    #endregion

    #region ExtensionFuctions
    /// <summary>
    /// Extension method to parse an enum value from an XElement child element.
    /// </summary>
    /// <typeparam name="T">The enum type to parse.</typeparam>
    /// <param name="element">The parent XElement.</param>
    /// <param name="name">The name of the child element containing the enum value.</param>
    /// <returns>The parsed enum value, or null if parsing fails.</returns>
    public static T? ToEnumNullable<T>(this XElement element, string name) where T : struct, Enum =>
        Enum.TryParse<T>((string?)element.Element(name), out var result) ? (T?)result : null;
    
    /// <summary>
    /// Extension method to parse a DateTime value from an XElement child element.
    /// </summary>
    /// <param name="element">The parent XElement.</param>
    /// <param name="name">The name of the child element containing the DateTime value.</param>
    /// <returns>The parsed DateTime value, or null if parsing fails.</returns>
    public static DateTime? ToDateTimeNullable(this XElement element, string name) =>
        DateTime.TryParse((string?)element.Element(name), out var result) ? (DateTime?)result : null;
    
    /// <summary>
    /// Extension method to parse a double value from an XElement child element.
    /// </summary>
    /// <param name="element">The parent XElement.</param>
    /// <param name="name">The name of the child element containing the double value.</param>
    /// <returns>The parsed double value, or null if parsing fails.</returns>
    public static double? ToDoubleNullable(this XElement element, string name) =>
        double.TryParse((string?)element.Element(name), out var result) ? (double?)result : null;
    
    /// <summary>
    /// Extension method to parse an integer value from an XElement child element.
    /// </summary>
    /// <param name="element">The parent XElement.</param>
    /// <param name="name">The name of the child element containing the integer value.</param>
    /// <returns>The parsed integer value, or null if parsing fails.</returns>
    public static int? ToIntNullable(this XElement element, string name) =>
        int.TryParse((string?)element.Element(name), out var result) ? (int?)result : null;
    #endregion

}