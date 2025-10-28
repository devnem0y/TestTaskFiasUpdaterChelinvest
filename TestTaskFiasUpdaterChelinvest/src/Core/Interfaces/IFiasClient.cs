using TestTaskFiasUpdaterChelinvest.Core.Entities;

namespace TestTaskFiasUpdaterChelinvest.Core.Interfaces;

public interface IFiasClient
{
    Task<FiasFileInfo> GetLatestDeltaInfoAsync();
    Task DownloadFileAsync(string url, string outputPath);
    Task<bool> CheckServiceAvailabilityAsync();
}