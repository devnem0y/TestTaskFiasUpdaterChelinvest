using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Serialization;
using TestTaskFiasUpdaterChelinvest.Core.Entities;
using TestTaskFiasUpdaterChelinvest.Core.Interfaces;

namespace TestTaskFiasUpdaterChelinvest.Services;

using System;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;

public class FiasHttpClient : IFiasClient
{
    private readonly HttpClient _httpClient;
    
    public FiasHttpClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<FiasFileInfo?> GetLatestDeltaInfoAsync()
    {
        var response = await _httpClient.GetStringAsync(Config.ServiceUrl);
    
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            NumberHandling = JsonNumberHandling.AllowReadingFromString
        };
    
        var items = JsonSerializer.Deserialize<FiasDownloadInfo[]>(response, options);

        return items?
            .Where(x => !string.IsNullOrEmpty(x.GarXMLDeltaURL))
            .Select(x => new FiasFileInfo
            {
                Version = x.VersionId.ToString(),
                Date = DateTime.ParseExact(x.Date, "dd.MM.yyyy", CultureInfo.InvariantCulture),
                DownloadUrl = x.GarXMLDeltaURL
            })
            .MaxBy(x => x.Date);
    }
    
    public async Task<bool> CheckServiceAvailabilityAsync()
    {
        try
        {
            var response = await _httpClient.GetAsync(Config.BaseUrl);
            response.EnsureSuccessStatusCode();
            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Сервер недоступен: {ex.Message}");
            return false; 
        }
    }
    
    public async Task DownloadFileAsync(string url, string outputPath)
    {
        var response = await _httpClient.GetAsync(url);
        await using var fs = File.Create(outputPath);
        await response.Content.CopyToAsync(fs);
    }
}