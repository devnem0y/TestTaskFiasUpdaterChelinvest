namespace TestTaskFiasUpdaterChelinvest.Core.Interfaces;

public interface IArchiveProcessor
{
    void ExtractArchive(string archivePath, string outputDir);
}