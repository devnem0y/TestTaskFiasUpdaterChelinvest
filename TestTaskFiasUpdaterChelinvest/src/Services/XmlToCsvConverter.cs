using System.Xml;
using TestTaskFiasUpdaterChelinvest.Core.Entities;
using TestTaskFiasUpdaterChelinvest.Core.Interfaces;

namespace TestTaskFiasUpdaterChelinvest.Services;

public class XmlToCsvConverter : IXmlConverter
{
    public void ConvertXmlToCsv(string xmlPath, string xsdPath, string csvOutputPath)
    {
        var xmlDoc = new XmlDocument();
        xmlDoc.Load(xmlPath);
        
        var root = xmlDoc.DocumentElement;
        var recordNodes = root!.ChildNodes;
        var csvFields = CollectCsvFields(recordNodes);
        
        using var writer = new StreamWriter(csvOutputPath, false, Config.Encoding);
        WriteCsvHeader(writer, csvFields);
        WriteCsvData(writer, recordNodes, csvFields);
    }

    private static List<CsvField> CollectCsvFields(XmlNodeList recordNodes)
    {
        var fields = new Dictionary<string, CsvField>();
        var fieldOrder = new List<string>();

        foreach (XmlNode recordNode in recordNodes)
        {
            foreach (XmlNode childNode in recordNode.ChildNodes)
            {
                if (childNode.NodeType != XmlNodeType.Element) continue;

                var fieldName = childNode.Name;
                if (fields.ContainsKey(fieldName)) continue;
                
                fields.Add(fieldName, new CsvField(fieldName, false));
                fieldOrder.Add(fieldName);
            }
            
            if (!Config.IncludeXmlAttributes || recordNode.Attributes == null) continue;
            
            foreach (XmlAttribute attr in recordNode.Attributes)
            {
                var attrName = $"@{attr.Name}";
                if (fields.ContainsKey(attrName)) continue;
                
                fields.Add(attrName, new CsvField(attr.Name, true));
                fieldOrder.Add(attrName);
            }
        }

        return fieldOrder.ConvertAll(name => fields[name]);
    }

    private static void WriteCsvHeader(TextWriter writer, List<CsvField> fields)
    {
        var headers = fields.ConvertAll(f => EscapeCsvValue(f.DisplayName, Config.CsvDelimiter));
        writer.WriteLine(string.Join(Config.CsvDelimiter, headers));
    }

    private static void WriteCsvData(TextWriter writer, XmlNodeList recordNodes, IReadOnlyCollection<CsvField> fields)
    {
        foreach (XmlNode recordNode in recordNodes)
        {
            var values = fields.Select(field => field.IsAttribute
                    ? recordNode.Attributes?[field.OriginalName]?.Value ?? ""
                    : recordNode.SelectSingleNode(field.OriginalName)?.InnerText ?? "")
                .Select(value => EscapeCsvValue(value, Config.CsvDelimiter))
                .ToList();
            writer.WriteLine(string.Join(Config.CsvDelimiter, values));
        }}

    private static string EscapeCsvValue(string value, string delimiter)
    {
        if (string.IsNullOrEmpty(value)) return "";
        
        var needsQuotes = value.Contains(delimiter) 
                          || value.Contains('"') 
                          || value.Contains('\n') 
                          || value.Contains('\r');

        return !needsQuotes ? value : $"\"{value.Replace("\"", "\"\"")}\"";
    }

    private record CsvField(string OriginalName, bool IsAttribute)
    {
        public string DisplayName => IsAttribute ? $"@{OriginalName}" : OriginalName;
    }
}