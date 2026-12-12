using ExcelExporter.Models;

namespace ExcelExporter.Abstractions
{
    public interface IExcelExportService
    {
        byte[] ExportSimple<T>(IEnumerable<T> data, string sheetName = "Sheet1");
        byte[] Export<T>(IEnumerable<T> data, ExcelReportOptions? options = null);
    }
}
