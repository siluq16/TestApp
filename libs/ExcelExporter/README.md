# ExcelExporter

Thư viện xuất báo cáo Excel (`.xlsx`) cho .NET sử dụng **ClosedXML**, hỗ trợ Fluent Builder, Theme màu sắc, Zebra Striping, Freeze Header, AutoFilter và công thức Excel tự động (`SUM`, `AVERAGE`, `COUNTA`, `MIN`, `MAX`).

## Cài đặt & Đăng ký DI

```csharp
using ExcelExporter;

builder.Services.AddExcelExporter();
```

## Cách sử dụng

### 1. Xuất nhanh (Simple)
```csharp
byte[] bytes = _excelExportService.ExportSimple(products, "Products");
```

### 2. Xuất báo cáo chuẩn bằng Fluent Builder
```csharp
using ExcelExporter.Builders;
using ExcelExporter.Models;

var options = ExcelReportBuilder<ProductDto>.Create("BÁO CÁO DANH SÁCH SẢN PHẨM")
    .WithSheetName("SanPham")
    .WithSubtitle("Hệ thống quản lý")
    .WithMetadata("Ngày xuất", DateTime.Now.ToString("dd/MM/yyyy HH:mm"))
    .WithTheme(ExcelThemes.OceanBlue)
    .IncludeRowNumber()
    .AddColumn(x => x.sku, c => c.Header("Mã SKU").Center().Width(16))
    .AddColumn(x => x.name, c => c.Header("Tên sản phẩm").Width(30))
    .AddColumn(x => x.quantity, c => c.Header("Số lượng").Format("#,##0").Sum())
    .AddColumn(x => x.price, c => c.Header("Đơn giá").Format("#,##0 \"₫\"").Average())
    .Build();

byte[] bytes = _excelExportService.Export(products, options);
```
