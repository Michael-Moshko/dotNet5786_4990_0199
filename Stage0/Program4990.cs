namespace Stage0;
partial class Program
{
    static void Main(string[] args)
    {
        welcome4990();
        welcome0199();
        Console.ReadKey();
    }

    static partial void welcome0199();
    private static void welcome4990()
    {
        Console.WriteLine("Enter your name: ");
        string name = Console.ReadLine()!;
        Console.WriteLine("{0}, welcome to my first application", name);
    }
}
