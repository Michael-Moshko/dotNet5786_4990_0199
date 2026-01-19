namespace BlApi;

/// <summary>
/// Simple factory for creating the BL facade (`IBl`).
/// Note: current implementation returns a new instance each time.
/// </summary>
public static class Factory
{
    public static IBl Get() => new BlImplementation.Bl();
}
