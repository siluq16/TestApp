namespace ExcelExporter.Models
{
    public class ExcelColumnConfig
    {
        public string PropertyName { get; set; } = string.Empty;
        public string HeaderText { get; set; } = string.Empty;
        public int Order { get; set; } = 0;
        public double? Width { get; set; }
        public string? NumberFormat { get; set; }
        public ExcelHorizontalAlignment Alignment { get; set; } = ExcelHorizontalAlignment.Auto;
        public ExcelAggregationType Aggregation { get; set; } = ExcelAggregationType.None;
        public bool IsVisible { get; set; } = true;
        public Func<object?, object?>? ValueFormatter { get; set; }
        public string? GroupHeader { get; set; }
        public string? FormulaTemplate { get; set; } // Vd: "=E{row}*F{row}"
        public List<ExcelConditionalRule> ConditionalRules { get; set; } = new List<ExcelConditionalRule>();
    }
}
