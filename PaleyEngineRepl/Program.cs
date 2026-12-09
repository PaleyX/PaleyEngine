using PaleyEngine;
using System.Reflection;
using System.Xml.Linq;

var engine = new PaleyEngine.PaleyEngine(@"C:\Databases\Test\lk100m\info.lki");

QueryResult? result = null;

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
            case '>':
                DumpUrns();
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

void RunCount(string command)
{
    var a = Assembly.GetExecutingAssembly();

    using var stream = a.GetManifestResourceStream($"PaleyEngineRepl.Samples.T100m.{command}.xml");
    if (stream is null)
    {
        throw new PaleyEngineException($"Cannot find schema resource: {command}");
    }

    var document = XDocument.Load(stream);

    result = engine.Execute(document);

    Console.WriteLine($"Universe: {result.UniverseCount:N0}");
    Console.WriteLine($"Selection: {result.SelectionCount:N0}");
}

void DumpUrns()
{
    if (result is null)
    {
        Console.WriteLine("No query result available.");
        return;
    }

    var count = 0;

    foreach (var urn in engine.GetUrns(result))
    {
        //Console.WriteLine(urn);
        count++;
    }
    Console.WriteLine($"Total URNs: {count:N0}");
}
