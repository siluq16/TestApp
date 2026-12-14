# ExcelExporter (v1.3.0)

Thư viện xuất báo cáo Excel (`.xlsx`) độc lập cho .NET sử dụng **ClosedXML** + **Compiled Expression Delegate**.

## Tính năng chính
- **Xuất nhanh:** `ExportSimple<T>` (tự quét property hoặc đọc `[ExcelColumn]`).
- **Fluent Builder:** `ExcelReportBuilder<T>` (Theme, Banner, Logo PNG, Header 2 tầng, Cột công thức `AddFormulaColumn`, `GroupBy` + `SUBTOTAL`, Conditional Formatting, Chữ ký, In A4 ngang).
- **Multi-Sheet Workbook:** `ExportWorkbook` + `SheetRangeInfo` tự động liên kết công thức xuyên sheet.
- **Xuất từ Template có sẵn Biểu đồ / PivotTable:** `ExportFromTemplate` (từ đường dẫn file, tự thay `{{Placeholder}}`).

## Đăng ký DI
```csharp
using ExcelExporter;

builder.Services.AddExcelExporter();
```

## Ví dụ nhanh

### 1. Xuất báo cáo chuẩn bằng Fluent Builder
```csharp
var options = ExcelReportBuilder<ProductDto>.Create("BÁO CÁO TỒN KHO")
    .WithSheetName("SanPham")
    .WithTheme(ExcelThemes.OceanBlue)
    .WithLogo(logoBytes)
    .IncludeRowNumber()
    .AddColumn(x => x.sku, c => c.InGroup("THÔNG TIN").Header("Mã SKU").Center())
    .AddColumn(x => x.quantity, c => c.InGroup("GIÁ TRỊ").Header("Số lượng").Sum().HighlightWhenLessOrEqual(15))
    .AddFormulaColumn("Thành tiền", "=C{row}*D{row}", c => c.InGroup("GIÁ TRỊ").Format("#,##0 \"₫\"").Sum())
    .WithPrintSetup(new ExcelPrintOptions { Landscape = true })
    .Build();

byte[] bytes = _excelExportService.Export(products, options);
```

### 2. Multi-Sheet với `SheetRangeInfo` động
```csharp
byte[] bytes = _excelExportService.ExportWorkbook(wb =>
{
    wb.AddSheet(products, detailOptions, out var range);
    wb.AddSummarySheet(new ExcelSummarySheetOptions
    {
        SheetName = "TongQuan",
        Title = "TỔNG HỢP",
        Kpis = new List<ExcelKpiItem>
        {
            new ExcelKpiItem { Label = "Tổng SL", FormulaA1 = $"=SUM({range.SheetName}!E{range.FirstDataRow}:E{range.LastDataRow})" }
        }
    }, insertFirst: true);
});
```

### 3. Xuất từ Template có sẵn biểu đồ
```csharp
byte[] bytes = _excelExportService.ExportFromTemplate(
    templatePath: "Templates/RevenueTemplate.xlsx",
    dataSheetName: "Data",
    data: revenues,
    startRow: 2,
    placeholders: new Dictionary<string, object?> { ["ReportDate"] = "14/12/2026" });
```
