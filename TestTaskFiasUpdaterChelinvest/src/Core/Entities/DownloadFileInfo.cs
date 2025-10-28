using System.Text.Json.Serialization;

namespace TestTaskFiasUpdaterChelinvest.Core.Entities;

public class FiasDownloadInfo
{
    [JsonPropertyName("VersionId")] public int VersionId { get; set; }
    [JsonPropertyName("Date")] public string Date { get; set; }
    [JsonPropertyName("GarXMLDeltaURL")] public string GarXMLDeltaURL { get; set; }
}