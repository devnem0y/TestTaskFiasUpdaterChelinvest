namespace TestTaskFiasUpdaterChelinvest.Core.Interfaces;

public interface IXmlConverter
{
    void ConvertXmlToCsv(string xmlPath, string xsdPath, string csvOutputPath);
}