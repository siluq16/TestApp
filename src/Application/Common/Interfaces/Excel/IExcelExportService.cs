using Application.Common.Models.Excel;
using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Common.Interfaces.Excel
{
    public interface IExcelExportService
    {
        byte[] ExportSimple<T>(IEnumerable<T> data, string sheetName = "Sheet1");
        byte[] Export<T>(IEnumerable<T> data, ExcelReportOptions? options = null);
    }
}
