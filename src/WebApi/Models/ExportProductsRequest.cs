using Application.Common.Models.Excel;

namespace WebApi.Models
{
    public class ExportProductsRequest
    {
        public string Title { get; set; } = "BÁO CÁO SẢN PHẨM";
        public string? Subtitle { get; set; }
        public string SheetName { get; set; } = "SanPham";
        public string? ThemeName { get; set; } // "OceanBlue" | "EmeraldGreen" | "SlateGray"
        public string? CustomHeaderColorHex { get; set; } // vd: "#8E24AA"
        public bool IncludeRowNumber { get; set; } = true;
        public List<ExportColumnRequest> Columns { get; set; } = new();
    }

    public class ExportColumnRequest
    {
        public string PropertyName { get; set; } = string.Empty;
        public string HeaderText { get; set; } = string.Empty;
        public int Order { get; set; }
        public double? Width { get; set; }
        public string? NumberFormat { get; set; }
        public ExcelHorizontalAlignment Alignment { get; set; } = ExcelHorizontalAlignment.Auto;
        public ExcelAggregationType Aggregation { get; set; } = ExcelAggregationType.None;
    }
}
