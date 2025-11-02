namespace Dal;

internal static class Config
{
    internal const int startOrderId = 1;
    private static int nextOrderId = startOrderId;
    internal static int NextOrderId { get => nextOrderId++; }
}
