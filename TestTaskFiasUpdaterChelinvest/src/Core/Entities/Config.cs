using System.Text;

namespace TestTaskFiasUpdaterChelinvest.Core.Entities;

using System;
using System.IO;

public static class Config
{
    public const string BaseUrl = "https://fias.nalog.ru";
    public const string ServiceUrl = BaseUrl + "/WebServices/Public/GetAllDownloadFileInfo";
    public const string XsdUrl = BaseUrl + "/docs/gar_schemas.zip";
    
    private static readonly string DesktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
    public static readonly string BaseDirectory = Path.Combine(DesktopPath, "FiasUpdaterTestTask");
    public static readonly string ExtractedDir = Path.Combine(BaseDirectory, "extracted");
    public static readonly string SchemaXsdDir = Path.Combine(BaseDirectory, "schemaxsd");
    public static readonly string ConvertedCsvDir = Path.Combine(BaseDirectory, "csv");
    
    public static Encoding Encoding => Encoding.UTF8;
    public static string FileXmlSearchPattern => "*.xml";
    public static string FileXsdSearchPattern => "*.xsd";
    public static string CsvDelimiter => ";";
    public static bool IncludeXmlAttributes => true;

    public static void Initialize()
    {
        Directory.CreateDirectory(BaseDirectory);
        Directory.CreateDirectory(ExtractedDir);
        Directory.CreateDirectory(SchemaXsdDir);
        Directory.CreateDirectory(ConvertedCsvDir);
    }
}