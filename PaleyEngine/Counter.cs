using PaleyEngine.Database;
using System.Diagnostics;
using System.Xml.Linq;
using static System.Collections.Specialized.BitVector32;

namespace PaleyEngine;

/// <summary>
/// Executes query logic against a database and produces the
/// corresponding selection bitmap.
///
/// The resulting bitmap and associated statistics are returned
/// as a <see cref="QueryResult"/>.
/// </summary>
internal sealed class Counter
{
    private readonly PaleyDatabase _database;

    internal Counter(PaleyDatabase database)
    {
        _database = database;
    }

    internal QueryResult Execute(XDocument document)
    {
        Tools.ValidateXml(
            document,
            "PaleyEngine.Xml.CountSchema.xsd");

        var countLevel =
            document.Root?.Attribute("lev")?.Value;

        var selectionRoot =
            document.Root?.Element("selection");

        var vectorStack = new VectorStack(_database);

        vectorStack.Push(LogicType.And);

        var universeCount =
            vectorStack.GetTopTally();

        var elements =
            selectionRoot?.Elements();

        if (elements?.Any() == true)
        {
            Debug.Assert(vectorStack.Size == 1);

            ParseAndCount(
                elements,
                LogicType.And,
                vectorStack);
        }

        Debug.Assert(vectorStack.Size == 1);

        if (!string.IsNullOrWhiteSpace(countLevel))
        {
            ApplyCountLevel(
                countLevel,
                vectorStack);
        }

        var resultVector =
            vectorStack.GetTopVector();

        var selectionCount =
            resultVector.Tally();

        return new QueryResult(
            resultVector,
            universeCount,
            selectionCount);
    }

    internal ProfileResult Profile(QueryResult queryResult, string attributeName)
    {
        var values = _database.GetValueEntries(attributeName).ToList();

        var vector = new BitVector(_database);

        var result = new ProfileResult();

        foreach (var value in values)
        {
            vector.GetData(value);
            var universe = vector.Tally();

            vector.AndVector(queryResult.BitVector);
            var selection = vector.Tally();

            vector.Clear();

            var item = new ProfileItem
            (
                value.Value,
                value.Description,
                selection,
                universe
            );

            result.Items.Add(item);
        }

        return result;
    }

    private void ApplyCountLevel(string countLevel, VectorStack vectorStack)
    {
        Debug.Assert(!string.IsNullOrWhiteSpace(countLevel));

        if (string.Compare(countLevel, "individual", StringComparison.OrdinalIgnoreCase) == 0
            ||
            string.Compare(countLevel, "individuals", StringComparison.OrdinalIgnoreCase) == 0)
            return;

        var value = _database.GetFilter(countLevel);
        if (value == null)
            throw new PaleyEngineException($"Unable to locate filter: {countLevel}");

        var vector = new BitVector(_database.DataFile, _database.FileLength, _database.FileSplit, _database.BitmapLength);

        vector.GetData(value);

        vectorStack.ApplyLevel(vector);
    }

    private void ParseAndCount(IEnumerable<XElement> elements, LogicType logicType, VectorStack vectorStack)
    {
        ArgumentNullException.ThrowIfNull(elements);
        ArgumentNullException.ThrowIfNull(vectorStack);

        foreach (var element in elements)
        {
            // TODO: check for disabled attribute
            //if (IsDisabled(node))
            //    continue;

            switch(element.Name.LocalName)
            {
                case "attr":
                    {
                        vectorStack.Push(LogicType.Or);
                        ProcessAttributeXml(element, vectorStack);
                        vectorStack.Pop(logicType);
                    }
                    break;
                case "logic":
                    {
                        ProcessLogicXml(element, logicType, vectorStack);
                    }
                    break;
                case "library":
                    {
                        ProcessLibraryXml(element, logicType, vectorStack);
                    }
                    break;
                default:
                    throw new PaleyEngineException($"Unknown logic element: {element.Name.LocalName}");
            }
        }
    }

    private void ProcessAttributeXml(XElement attributeElement, VectorStack vectorStack)
    {
        ArgumentNullException.ThrowIfNull(attributeElement);
        ArgumentNullException.ThrowIfNull(vectorStack);

        Debug.Assert(attributeElement.Name.LocalName == "attr");
        Debug.Assert(vectorStack.Size > 0);
        Debug.Assert(_database != null);

        var id = attributeElement.Attribute("id")!.Value;
        var op = attributeElement.Attribute("op")!.Value;
        var lv = attributeElement.Attribute("lev")!.Value;

        if (op == "=")
        {
            ProcessAttributeXmlSimple(attributeElement.Elements(), id, vectorStack);
        }
        else
        {
            throw new NotImplementedException($"Unsupported operator '{op}' in ProcessAttributeXML");
        }
    }

    private void ProcessLogicXml(XElement logicElement, LogicType logicType, VectorStack vectorStack)
    {
        Debug.Assert(logicElement.Name.LocalName == "logic");
        Debug.Assert(vectorStack.Size > 0);
        Debug.Assert(_database != null);

        var type = logicElement.Attribute("type")!.Value.ToUpper();
        var logicTypeThis = type switch
        {
            "OR" => LogicType.Or,
            "AND" => LogicType.And,
            "NOT" => LogicType.Not,
            _ => throw new PaleyEngineException("Unknown logic type")
        };

        //ShowAudit(new FcData.AuditEventArgs(FcData.AuditType.LogicStart, type));

        vectorStack.Push(logicTypeThis);
        if (logicElement.Elements().Any())
        {
            ParseAndCount(logicElement.Elements(), logicTypeThis, vectorStack);
        }

        vectorStack.Pop(logicType);

        //ShowAudit(new FcData.AuditEventArgs(FcData.AuditType.LogicEnd, type));
    }

    private void ProcessLibraryXml(XElement libraryElement, LogicType logicType, VectorStack vectorStack)
    {
        Debug.Assert(libraryElement.Name.LocalName == "library");

        try
        {
            // checked by xsd so know it isn't null
            var id = libraryElement.Attribute("id")!.Value;

            // id -> guid - the xsd has already validated it as a guid
            var guid = Guid.Parse(id);

            // get the library 
            var library = _database.LibraryStore.GetLibrary(guid);
            if (library is null)
            {
                throw new PaleyEngineException($"Cannot retrieve library: {guid}");
            }

            var logic = XDocument.Parse(library.Definition);

            // again, the xsd has validated the xml
            var selection = logic.Element("Library")!.Element("selection")!;

            vectorStack.Push(LogicType.And);
            ParseAndCount(selection.Elements(), LogicType.And, vectorStack);
            vectorStack.Pop(logicType);
        }
        catch (Exception e)
        {
            throw new PaleyEngineException("Error processing library", e);
        }
    }
    
    private void ProcessAttributeXmlSimple(IEnumerable<XElement> elements, string attribute, VectorStack vectorStack)
    {
        Debug.Assert(elements != null);
        Debug.Assert(vectorStack != null);

        foreach (var element in elements)
        {
            var value = _database.GetValue(attribute, element.Value);

            vectorStack.OrValue(value);
        }
    }
}
