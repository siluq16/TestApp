using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Common.Models.Excel
{
    public class ExcelReportOptions
    {
        public string SheetName { get; set; } = "Report";
        public bool IncludeRowNumber { get; set; } = true;
        public string RowNumberHeader { get; set; } = "STT";
        public bool FreezeHeader { get; set; } = true;
        public bool EnableAutoFilter { get; set; } = true;
        public bool AutoFitColumns { get; set; } = true;
        public bool ShowGridLines { get; set; } = true;

        public ExcelHeaderOptions Header { get; set; } = new();
        public ExcelThemeOptions Theme { get; set; } = ExcelThemes.OceanBlue;
        public List<ExcelColumnConfig> Columns { get; set; } = new();
    }
}
