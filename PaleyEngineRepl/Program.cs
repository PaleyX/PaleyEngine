using System.Diagnostics;
using PaleyEngine;
using System.Reflection;
using System.Xml.Linq;

while (true)
{
    try
    {
        Console.Write("> ");
        var command = Console.ReadLine();

        if (string.IsNullOrWhiteSpace(command))
        {
            continue;
        }

        switch (command.First())
        {
            case '&':
                RunCount(command[1..]);
                break;
            default:
                Console.WriteLine($"Unknown command: {command}");
                break;
        }
    }
    catch (Exception e)
    {
        var color = Console.ForegroundColor;
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine(e.Message);
        Console.ForegroundColor = color;
    }
}

static void RunCount(string command)
{
    var a = Assembly.GetExecutingAssembly();

    using var stream = a.GetManifestResourceStream($"PaleyEngineRepl.Samples.T100m.{command}.xml");
    if (stream is null)
    {
        throw new PaleyEngineException($"Cannot find schema resource: {command}");
    }

    var document = XDocument.Load(stream);

    var sw = Stopwatch.StartNew();
    var paleyEngine = new PaleyEngine.PaleyEngine();
    //paleyEngine.OpenDatabase(@"C:\Users\jonat\source\repos\FreshCount - Original\DB\info.lki");
    //paleyEngine.OpenDatabase(@"C:\Databases\Test\lk\info.lki");
    paleyEngine.OpenDatabase(@"C:\Databases\Test\lk100m\info.lki");
    sw.Stop();
    
    var count = paleyEngine.Count(document);
    Console.WriteLine($"Count: {count:N0}");
    Console.WriteLine($"Time: {sw.ElapsedMilliseconds}ms");
}
