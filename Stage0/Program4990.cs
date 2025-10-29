internal class Program
{
    private static void Main(string[] args)
    {
        welcome4990();
        Console.ReadKey();
    }

    private static void welcome4990()
    {
        Console.WriteLine("Enter your name: ");
        string name = Console.ReadLine() ?? "Guest";
        Console.WriteLine("{0}, welcome to my first application", name);
    }
}