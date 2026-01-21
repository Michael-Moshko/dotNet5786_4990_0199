namespace DalApi;
using System.Xml.Linq;

/// <summary>
/// Loads DAL implementation selection from `..\xml\dal-config.xml`.
///
/// The configuration determines:
/// - which DAL package (assembly) to load
/// - the namespace and class name containing the DAL singleton
///
/// Used by `DalApi.Factory` to resolve the chosen implementation at runtime.
/// </summary>
static class DalConfig
{
    /// <summary>
    /// DAL implementation descriptor parsed from configuration.
    /// </summary>
    internal record DalImplementation(
    string Package, // package/dll name
    string Namespace, // namespace where DAL implementation class is contained in
    string Class // DAL implementation class name
    );

    internal static string s_dalName;
    internal static Dictionary<string, DalImplementation> s_dalPackages;

    /// <summary>
    /// Loads and parses the DAL configuration XML once.
    /// </summary>
    static DalConfig()
    {
        XElement dalConfig = XElement.Load(@"..\xml\dal-config.xml") ??
            throw new DalConfigException("dal-config.xml file is not found");

        s_dalName =
            dalConfig.Element("dal")?.Value ?? throw new DalConfigException("<dal> element is missing");

        var packages = dalConfig.Element("dal-packages")?.Elements() ??
            throw new DalConfigException("<dal-packages> element is missing");

        s_dalPackages = (from item in packages
                         let pkg = item.Value
                         let ns = item.Attribute("namespace")?.Value ?? "Dal"
                         let cls = item.Attribute("class")?.Value ?? pkg
                         select (item.Name, new DalImplementation(pkg, ns, cls))
                        ).ToDictionary(p => "" + p.Name, p => p.Item2);
    }
}

/// <summary>
/// Exception thrown when DAL configuration cannot be loaded or parsed.
/// </summary>
[Serializable]
public class DalConfigException : Exception
{
    public DalConfigException(string msg) : base(msg) { }
    public DalConfigException(string msg, Exception ex) : base(msg, ex) { }
}
