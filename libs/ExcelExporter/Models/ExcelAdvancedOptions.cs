namespace ExcelExporter.Models
{
    public enum ExcelConditionOperator
    {
        LessThanOrEqual = 0,
        GreaterThanOrEqual = 1,
        Equals = 2
    }

    public class ExcelConditionalRule
    {
        public ExcelConditionOperator Operator { get; set; }
        public double? NumericValue { get; set; }
        public string? TextValue { get; set; }
        public string BackgroundHex { get; set; } = "#FFEBEE";
        public string TextHex { get; set; } = "#C62828";
        public bool Bold { get; set; } = true;
    }

    public class ExcelPrintOptions
    {
        public bool Landscape { get; set; } = true;
        public bool FitToOnePageWide { get; set; } = true;
        public bool RepeatHeaderRows { get; set; } = true;
        public bool ShowPageNumbers { get; set; } = true;
    }

    public class SignatureItem
    {
        public string Title { get; set; } = string.Empty;
        public string Note { get; set; } = "(Ký, ghi rõ họ tên)";
    }

    public class ExcelSignatureOptions
    {
        public string? DateLocationText { get; set; }
        public List<SignatureItem> Signers { get; set; } = new List<SignatureItem>();
    }

    public class ExcelKpiItem
    {
        public string Label { get; set; } = string.Empty;
        public string FormulaA1 { get; set; } = string.Empty;
        public string? NumberFormat { get; set; }
    }

    public class ExcelSummarySheetOptions
    {
        public string SheetName { get; set; } = "TongQuan";
        public string Title { get; set; } = "BÁO CÁO TỔNG HỢP";
        public string? Subtitle { get; set; }
        public ExcelThemeOptions Theme { get; set; } = ExcelThemes.OceanBlue;
        public List<ExcelKpiItem> Kpis { get; set; } = new List<ExcelKpiItem>();
    }
}