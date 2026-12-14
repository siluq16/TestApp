using Application.Features.Products.Dto;
using ExcelExporter.Abstractions;
using ExcelExporter.Builders;
using ExcelExporter.Models;
using WebApi.Models;

namespace WebApi.Services
{
    public class ExcelFileResponse
    {
        public const string ExcelContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

        public byte[] Content { get; set; } = Array.Empty<byte>();
        public string ContentType { get; set; } = ExcelContentType;
        public string FileName { get; set; } = string.Empty;
    }

    public class ProductReportService
    {
        private readonly IExcelExportService _excelExportService;
        private readonly IWebHostEnvironment _env;

        public ProductReportService(IExcelExportService excelExportService, IWebHostEnvironment env)
        {
            _excelExportService = excelExportService;
            _env = env;
        }

        private byte[]? LoadLogoBytes()
        {
            var logoPath = Path.Combine(_env.ContentRootPath, "Assets", "logo.png");
            return File.Exists(logoPath) ? File.ReadAllBytes(logoPath) : null;
        }

        public ExcelFileResponse ExportSimple(List<ProductDto> products)
        {
            var bytes = _excelExportService.ExportSimple(products, "Products");
            return new ExcelFileResponse
            {
                Content = bytes,
                FileName = $"Products_Simple_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx"
            };
        }

        public ExcelFileResponse ExportStandard(List<ProductDto> products)
        {
            var options = ExcelReportBuilder<ProductDto>.Create("BÁO CÁO DANH SÁCH SẢN PHẨM")
                .WithSheetName("SanPham")
                .WithSubtitle("Hệ thống quản lý TestApp")
                .WithMetadata("Ngày xuất", DateTime.Now.ToString("dd/MM/yyyy HH:mm"))
                .WithMetadataAlignment(ExcelHorizontalAlignment.Right)
                .WithTheme(ExcelThemes.OceanBlue)
                .IncludeRowNumber()
                .GroupBy(x => x.price, val => (decimal)val! >= 5000000m
                    ? "Cao cấp (>= 5.000.000 ₫)"
                    : "Phổ thông (< 5.000.000 ₫)")
                .AddColumn(x => x.sku, c => c.Header("Mã SKU").Center().Width(16))
                .AddColumn(x => x.name, c => c.Header("Tên sản phẩm").Width(30))
                .AddColumn(x => x.description, c => c.Header("Mô tả").Width(35))
                .AddColumn(x => x.quantity, c => c.Header("Số lượng").Format("#,##0").Sum())
                .AddColumn(x => x.price, c => c.Header("Đơn giá (VNĐ)").Format("#,##0 \"₫\"").Average())
                .Build();

            return new ExcelFileResponse
            {
                Content = _excelExportService.Export(products, options),
                FileName = $"BaoCao_SanPham_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx"
            };
        }

        public ExcelFileResponse ExportCustom(List<ProductDto> products, ExportProductsRequest request)
        {
            var theme = request.ThemeName?.ToLowerInvariant() switch
            {
                "emeraldgreen" => ExcelThemes.EmeraldGreen,
                "slategray" => ExcelThemes.SlateGray,
                _ => ExcelThemes.OceanBlue
            };

            if (!string.IsNullOrWhiteSpace(request.CustomHeaderColorHex))
            {
                theme.TitleBackgroundHex = request.CustomHeaderColorHex;
                theme.HeaderBackgroundHex = request.CustomHeaderColorHex;
            }

            var options = new ExcelReportOptions
            {
                SheetName = request.SheetName,
                IncludeRowNumber = request.IncludeRowNumber,
                Theme = theme,
                Header = new ExcelHeaderOptions
                {
                    Title = request.Title,
                    Subtitle = request.Subtitle,
                    Metadata = new Dictionary<string, string>
                    {
                        ["Ngày xuất"] = DateTime.Now.ToString("dd/MM/yyyy HH:mm")
                    }
                },
                Columns = request.Columns.Select((c, idx) => new ExcelColumnConfig
                {
                    PropertyName = c.PropertyName,
                    HeaderText = string.IsNullOrWhiteSpace(c.HeaderText) ? c.PropertyName : c.HeaderText,
                    Order = c.Order == 0 ? idx : c.Order,
                    Width = c.Width,
                    NumberFormat = c.NumberFormat,
                    Alignment = c.Alignment,
                    Aggregation = c.Aggregation
                }).ToList()
            };

            return new ExcelFileResponse
            {
                Content = _excelExportService.Export(products, options),
                FileName = $"BaoCao_TuyChinh_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx"
            };
        }

        public ExcelFileResponse ExportAdvanced(List<ProductDto> products)
        {
            var lowStockProducts = products.Where(p => p.quantity <= 15).ToList();
            var logoBytes = LoadLogoBytes();

            var detailBuilder = ExcelReportBuilder<ProductDto>.Create("BÁO CÁO CHI TIẾT TỒN KHO SẢN PHẨM")
                .WithSheetName("ChiTietSanPham")
                .WithSubtitle("Hệ thống quản lý TestApp")
                .WithMetadata("Ngày xuất", DateTime.Now.ToString("dd/MM/yyyy HH:mm"))
                .WithMetadataAlignment(ExcelHorizontalAlignment.Right)
                .WithTheme(ExcelThemes.OceanBlue)
                .IncludeRowNumber()
                // .GroupBy(x => x.price, val => (decimal)val! >= 5000000m
                //     ? "Cao cấp (>= 5.000.000 ₫)"
                //     : "Phổ thông (< 5.000.000 ₫)")
                .AddColumn(x => x.sku, c => c.InGroup("THÔNG TIN SẢN PHẨM").Header("Mã SKU").Center().Width(14))
                .AddColumn(x => x.name, c => c.InGroup("THÔNG TIN SẢN PHẨM").Header("Tên sản phẩm"))
                .AddColumn(x => x.description, c => c.InGroup("THÔNG TIN SẢN PHẨM").Header("Mô tả"))
                .AddColumn(x => x.quantity, c => c.InGroup("TỒN KHO & GIÁ TRỊ").Header("Số lượng").Format("#,##0").Sum().HighlightWhenLessOrEqual(15))
                .AddColumn(x => x.price, c => c.InGroup("TỒN KHO & GIÁ TRỊ").Header("Đơn giá").Format("#,##0 \"₫\""))
                .AddFormulaColumn("Thành tiền", "={quantity}*{price}", c => c.InGroup("TỒN KHO & GIÁ TRỊ").Format("#,##0 \"₫\"").Right().Width(20).Sum())
                .WithPrintSetup(new ExcelPrintOptions { Landscape = true })
                .WithSignature(new ExcelSignatureOptions
                {
                    DateLocationText = $"Hà Nội, ngày {DateTime.Now:dd} tháng {DateTime.Now:MM} năm {DateTime.Now:yyyy}",
                    Signers = new List<SignatureItem>
                    {
                        new SignatureItem { Title = "Người lập biểu" },
                        new SignatureItem { Title = "Kế toán trưởng" },
                        new SignatureItem { Title = "Giám đốc", Note = "(Ký, đóng dấu)" }
                    }
                });

            if (logoBytes != null)
            {
                detailBuilder.WithLogo(logoBytes, widthPx: 90, heightPx: 40);
            }

            var detailOptions = detailBuilder.Build();

            var lowStockOptions = ExcelReportBuilder<ProductDto>.Create("DANH SÁCH SẢN PHẨM SẮP HẾT HÀNG (<= 15)")
                .WithSheetName("CanhBaoTonKho")
                .WithTheme(ExcelThemes.SlateGray)
                .IncludeRowNumber()
                .AddColumn(x => x.sku, c => c.Header("Mã SKU").Center().Width(16))
                .AddColumn(x => x.name, c => c.Header("Tên sản phẩm").Width(32))
                .AddColumn(x => x.quantity, c => c.Header("Số lượng còn").Format("#,##0").Sum().HighlightWhenLessOrEqual(15))
                .Build();

            var bytes = _excelExportService.ExportWorkbook(wb =>
            {
                wb.AddSheet(products, detailOptions, out var detailRange);
                wb.AddSheet(lowStockProducts, lowStockOptions);

                var skuCol = detailRange.GetColumnLetter("sku");
                var qtyCol = detailRange.GetColumnLetter("quantity");
                var totalCol = detailRange.GetColumnLetter("Thành tiền");

                var summaryOptions = new ExcelSummarySheetOptions
                {
                    SheetName = "TongQuan",
                    Title = "TỔNG HỢP QUẢN TRỊ KHO HÀNG",
                    Subtitle = $"Ngày lập: {DateTime.Now:dd/MM/yyyy HH:mm}",
                    Theme = ExcelThemes.EmeraldGreen,
                    Kpis = new List<ExcelKpiItem>
                    {
                        new ExcelKpiItem { Label = "Tổng số mặt hàng (SKU)", FormulaA1 = $"=COUNTA({detailRange.SheetName}!{skuCol}{detailRange.FirstDataRow}:{skuCol}{detailRange.LastDataRow})", NumberFormat = "#,##0" },
                        new ExcelKpiItem { Label = "Tổng số lượng tồn kho", FormulaA1 = $"=SUBTOTAL(9,{detailRange.SheetName}!{qtyCol}{detailRange.FirstDataRow}:{qtyCol}{detailRange.LastDataRow})", NumberFormat = "#,##0" },
                        new ExcelKpiItem { Label = "Tổng giá trị tồn kho", FormulaA1 = $"=SUBTOTAL(9,{detailRange.SheetName}!{totalCol}{detailRange.FirstDataRow}:{totalCol}{detailRange.LastDataRow})", NumberFormat = "#,##0 \"₫\"" },
                        new ExcelKpiItem { Label = "Số mặt hàng sắp hết (<= 15)", FormulaA1 = $"=COUNTIF({detailRange.SheetName}!{qtyCol}{detailRange.FirstDataRow}:{qtyCol}{detailRange.LastDataRow},\"<=15\")", NumberFormat = "#,##0" }
                    }
                };

                wb.AddSummarySheet(summaryOptions, insertFirst: true);
            });

            return new ExcelFileResponse
            {
                Content = bytes,
                FileName = $"BaoCao_QuanTriKho_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx"
            };
        }
    }
}
