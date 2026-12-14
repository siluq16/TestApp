namespace ExcelExporter.Models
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
        public string? GroupByProperty { get; set; }

        public ExcelHeaderOptions Header { get; set; } = new ExcelHeaderOptions();
        public ExcelThemeOptions Theme { get; set; } = ExcelThemes.OceanBlue;
        public List<ExcelColumnConfig> Columns { get; set; } = new List<ExcelColumnConfig>();
        public Func<object?, string>? GroupLabelFormatter { get; set; }
        public ExcelPrintOptions? PrintOptions { get; set; }
        public ExcelSignatureOptions? Signature { get; set; }
    }
}
