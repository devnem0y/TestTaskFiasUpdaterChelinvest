using System.Net;
using System.Security.Authentication;
using System.Text.RegularExpressions;
using TestTaskFiasUpdaterChelinvest.Core.Entities;
using TestTaskFiasUpdaterChelinvest.Core.Interfaces;
using TestTaskFiasUpdaterChelinvest.Services;

namespace TestTaskFiasUpdaterChelinvest.Console;

public static class Program
{
    public static async Task Main()
    {
        System.Console.WriteLine("Запуск обработки обновлений ФИАС");
        
        try
        {
            Config.Initialize();
            
            var httpClient = InitializeHttpClient();
            var services = SetupServices(httpClient);
            await CheckServiceAvailabilityWithRetries(services.FiasClient);
            var fiasInfo = await GetLatestFiasInfo(services.FiasClient);
            await ProcessFiasUpdateAsync(fiasInfo, services);
            await ConvertXmlFilesToCsv(services.XmlConverter);
        }
        catch (Exception ex)
        {
            System.Console.WriteLine($"Критическая ошибка: {ex.Message}");
#if DEBUG
            System.Console.WriteLine("\nStackTrace:\n" + ex.StackTrace);
#endif
            System.Console.ReadLine();
        }
    }
    
    private static HttpClient InitializeHttpClient()
    {
        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | SecurityProtocolType.Tls13;
        var handler = new HttpClientHandler
        {
            SslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13,
            ServerCertificateCustomValidationCallback = (_, _, _, _) => true
        };

        var httpClient = new HttpClient(handler) { Timeout = TimeSpan.FromMinutes(3) };
        return httpClient;
    }
    
    private static (IFiasClient FiasClient, IArchiveProcessor ArchiveProcessor, 
        IXmlConverter XmlConverter) SetupServices(HttpClient httpClient)
    {
        return (
            new FiasHttpClient(httpClient),
            new ArchiveProcessor(),
            new XmlToCsvConverter()
        );
    }

    private static async Task CheckServiceAvailabilityWithRetries(IFiasClient fiasClient)
    {
        const int maxAttempts = 3;
        var currentAttempt = 1;

        while (currentAttempt <= maxAttempts)
        {
            System.Console.WriteLine($"Попытка {currentAttempt}/{maxAttempts} проверки доступности сервиса...");
            try
            {
                var isAvailable = await fiasClient.CheckServiceAvailabilityAsync();
                if (isAvailable) return;
            }
            catch (Exception ex)
            {
                System.Console.WriteLine($"Ошибка при проверке доступности: {ex.Message}");
            }

            if (currentAttempt < maxAttempts)
                await Task.Delay(TimeSpan.FromSeconds(1));
        
            currentAttempt++;
        }

        throw new Exception("Сервис недоступен после всех попыток");
    }
    
    private static async Task<FiasFileInfo?> GetLatestFiasInfo(IFiasClient fiasClient)
    {
        System.Console.WriteLine("Получаем информацию о последнем обновлении...");
        var fileUpdateInfo = await fiasClient.GetLatestDeltaInfoAsync();
        System.Console.WriteLine($"Найдено обновление версии {fileUpdateInfo.Version} от {fileUpdateInfo?.Date:dd.MM.yyyy}");
        return fileUpdateInfo;
    }
    
    private static async Task ProcessFiasUpdateAsync(FiasFileInfo fiasFileInfo, 
        (IFiasClient FiasClient, IArchiveProcessor ArchiveProcessor, IXmlConverter XmlConverter) services)
    {
        var deltaArchivePath = Path.Combine(Config.BaseDirectory, $"fias_{fiasFileInfo.Version}.zip");
        System.Console.WriteLine($"Скачиваем архив в {deltaArchivePath}...");
        await services.FiasClient.DownloadFileAsync(fiasFileInfo.DownloadUrl, deltaArchivePath);

        System.Console.WriteLine($"Распаковываем архив в {Config.ExtractedDir}...");
        services.ArchiveProcessor.ExtractArchive(deltaArchivePath, Config.ExtractedDir);

        if (!Directory.EnumerateFiles(Config.BaseDirectory, Config.FileXsdSearchPattern).Any())
        {
            System.Console.WriteLine("Загружаем XSD схемы...");
            var XsdArchivePath = Path.Combine(Config.BaseDirectory, "xsd_temp.zip");
            await services.FiasClient.DownloadFileAsync(Config.XsdUrl, XsdArchivePath);
            services.ArchiveProcessor.ExtractArchive(XsdArchivePath, Config.SchemaXsdDir);
        }
    }
    
    private static async Task ConvertXmlFilesToCsv(IXmlConverter xmlConverter)
    {
        var xmlFiles = Directory.GetFiles(Config.ExtractedDir, Config.FileXmlSearchPattern, SearchOption.AllDirectories);
        var processedCount = 0;

        foreach (var xmlFile in xmlFiles)
        {
            var xsdPath = FindMatchingXsd(Config.SchemaXsdDir, xmlFile);
            if (string.IsNullOrEmpty(xsdPath))
            {
                System.Console.WriteLine($"XSD не найдена для: {Path.GetFileName(xmlFile)}");
                continue;
            }

            var csvName = $"{Path.GetFileNameWithoutExtension(xmlFile)}.csv";
            var csvPath = Path.Combine(Config.ConvertedCsvDir, csvName);

            System.Console.WriteLine($"Конвертация: {Path.GetFileName(xmlFile)}...");
            xmlConverter.ConvertXmlToCsv(xmlFile, xsdPath, csvPath);

            System.Console.WriteLine($"Создан CSV: {csvPath}");
            processedCount++;

            break; //TODO: Чтобы конвертировался только один файл
        }

        System.Console.WriteLine(processedCount > 0
            ? $"Обработка завершена! Успешно: {processedCount}/{xmlFiles.Length}"
            : "Не найдено XML-файлов с подходящими XSD");
    
        System.Console.ReadLine();
        await Task.CompletedTask;
    }

    private static string? FindMatchingXsd(string xsdDir, string xmlPath)
    {
        var xmlFileName = Path.GetFileNameWithoutExtension(xmlPath);
        var match = Regex.Match(xmlFileName, @"^([A-Z_]+?)_\d{8}_[a-f0-9-]+$", RegexOptions.IgnoreCase);
    
        if (!match.Success)
        {
            match = Regex.Match(xmlFileName, @"^([A-Z_]+?)_\d{8}");
            if (!match.Success) return null;
        }
    
        var basePrefix = match.Groups[1].Value;
        var xsdFiles = Directory.GetFiles(xsdDir, $"{basePrefix}{Config.FileXsdSearchPattern}", SearchOption.AllDirectories);
    
        return xsdFiles.FirstOrDefault();
    }
}