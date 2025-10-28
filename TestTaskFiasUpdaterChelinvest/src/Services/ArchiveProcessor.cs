using System.IO.Compression;
using TestTaskFiasUpdaterChelinvest.Core.Interfaces;

namespace TestTaskFiasUpdaterChelinvest.Services;

public class ArchiveProcessor : IArchiveProcessor
{
    public void ExtractArchive(string archivePath, string outputDir)
    {
        outputDir = Path.GetFullPath(outputDir);
        using var archive = ZipFile.OpenRead(archivePath);
        
        foreach (var entry in archive.Entries)
        {
            if (string.IsNullOrEmpty(entry.Name)) continue;
            
            var fullPath = Path.GetFullPath(Path.Combine(outputDir, entry.FullName));
            if (!fullPath.StartsWith(outputDir, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Попытка извлечения файла за пределы целевой директории!");
            
            var parentDir = Path.GetDirectoryName(fullPath);
            if (!Directory.Exists(parentDir)) Directory.CreateDirectory(parentDir);
            
            entry.ExtractToFile(fullPath, overwrite: true);
        }
    }
}