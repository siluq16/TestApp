using ExcelExporter.Models;

namespace ExcelExporter.Abstractions
{
    public interface IExcelWorkbookComposer
    {
        IExcelWorkbookComposer AddSummarySheet(ExcelSummarySheetOptions options, bool insertFirst = false);
        IExcelWorkbookComposer AddSheet<T>(IEnumerable<T> data, ExcelReportOptions options);
        IExcelWorkbookComposer AddSheet<T>(IEnumerable<T> data, ExcelReportOptions options, out SheetRangeInfo rangeInfo);
    }

    public interface IExcelExportService
    {
        byte[] ExportSimple<T>(IEnumerable<T> data, string sheetName = "Sheet1");
        byte[] Export<T>(IEnumerable<T> data, ExcelReportOptions? options = null);
        byte[] ExportWorkbook(Action<IExcelWorkbookComposer> configure);
        byte[] ExportFromTemplate<T>(
            string templatePath,
            string dataSheetName,
            IEnumerable<T> data,
            int startRow = 2,
            Dictionary<string, object?>? placeholders = null,
            List<ExcelColumnConfig>? columns = null);
    }
}
