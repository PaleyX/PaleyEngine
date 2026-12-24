using PaleyEngine.Database;
using System.Diagnostics;
using System.Xml.Linq;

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

        // checked by xsd so know it isn't null
        var id = libraryElement.Attribute("id")!.Value;

        //_database.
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

    //private void DumpPerms(VectorStack vectorStack, string? keycode = null, string keycode2 = null)
    //{
    //    Debug.Assert(vectorStack.Size == 1);

    //    // temp for now - will need a chosen path later
    //    var path = Path.Combine(Path.GetDirectoryName(_database.DataFile), "PermDump.txt");

    //    //TODO - write to CSV 

    //    using var writer = new StreamWriter(path);
    //    var vector = vectorStack.GetTopVector();

    //    using TemporaryFile tempSource = new(),
    //                        tempObject = new();

    //    vector.DumpVector(tempSource.Pathname);

    //    // Translate Temp 2 Perm
    //    var length = new FileInfo(_database.PermTemp).Length;

    //    //using (var translator = new UrnTranslator())
    //    //{
    //    //    translator.BinaryTempToPerm(tempSource.Pathname, tempObject.Pathname, _database.TempPerm, length);
    //    //}
    //    UrnTranslator.BinaryTempToPerm(tempSource.Pathname, tempObject.Pathname, _database.TempPerm, length);
    //    //LegacyUrnTranslator.BinaryTempToPerm(tempSource.Pathname, tempObject.Pathname, _database.TempPerm, length);


    //    var exported = CreateUrnsFromBitFile(writer, tempObject.Pathname, keycode, keycode2, vector.Tally());
    //}

    //private static int CreateUrnsFromBitFile(TextWriter writer, string dumpedPath, string keycode1, string keycode2, long expected)
    //{
    //    //Debug.Assert(HasCount());
    //    var currentTally = 0;

    //    using var stream = new FileStream(dumpedPath, FileMode.Open, FileAccess.Read, FileShare.None);
    //    using var reader = new BinaryReader(stream);

    //    var hasKeycode1 = !string.IsNullOrWhiteSpace(keycode1);
    //    var hasKeycode2 = !string.IsNullOrWhiteSpace(keycode2);

    //    //OnUrnExportProgress.Raise(this, new ProgressEventArgs(0, 100));

    //    int urn = 0;
    //    //int oldPercent = 0;

    //    const int TOREAD = 2048;

    //    for (; ; )
    //    {
    //        byte[] buffer = reader.ReadBytes(TOREAD);

    //        for (int i = 0; i < buffer.Length; i++)
    //        {
    //            byte b = buffer[i];
    //            int temp = 0;

    //            while (b > 0)
    //            {
    //                if ((b & 1) > 0)
    //                {
    //                    long write = urn + temp;

    //                    writer.Write(write.ToString());

    //                    if (hasKeycode1)
    //                    {
    //                        writer.Write(keycode1);

    //                        if (hasKeycode2)
    //                        {
    //                            writer.Write(keycode2);
    //                        }
    //                    }

    //                    writer.WriteLine();
    //                    ++currentTally;
    //                }

    //                b >>= 1;
    //                ++temp;
    //            }

    //            urn += 8;
    //        }

    //        // progress
    //        //if (currentTally > 0)
    //        //{
    //        //    int percent = (int)(((double)currentTally / (double)expected) * 100d);
    //        //    if (percent != oldPercent)
    //        //    {
    //        //        OnUrnExportProgress.Raise(this, new ProgressEventArgs(percent, 100));
    //        //        oldPercent = percent;
    //        //    }
    //        //}

    //        if (buffer.Length < TOREAD)
    //            break;
    //    }

    //    if (currentTally != expected)
    //    {
    //        throw new PaleyEngineException($"WARNING - Export didn't export all URNs. Exported {currentTally:N0} from {expected:N0}");
    //        //OnStatusText.Raise(this, new TextInfoEventArgs(string.Format("WARNING - Export didn't export all URNs. Exported {0:N0} from {1:N0}", currentTally, expected)));
    //    }

    //    //OnUrnExportProgress.Raise(this, new ProgressEventArgs(100, 100));

    //    return currentTally;
    //}

    ///// <summary>
    ///// Is there a current count active
    ///// </summary>
    ///// <returns>true if a count is currently active</returns>
    ////public bool HasCount()
    //{
    //    if (_VectorStack == null || _VectorStack.Size < 1)
    //        return false;

    //    return true;
    //}
}
