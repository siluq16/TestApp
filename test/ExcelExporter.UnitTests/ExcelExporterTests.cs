using ClosedXML.Excel;
using ExcelExporter.Builders;
using ExcelExporter.Models;
using ExcelExporter.Services;

namespace ExcelExporter.UnitTests
{
    public class ExcelExporterTests
    {
        private class SampleItem
        {
            public string Sku { get; set; } = string.Empty;
            public string Name { get; set; } = string.Empty;
            public int Quantity { get; set; }
            public decimal Price { get; set; }
            public string Category { get; set; } = string.Empty;
        }

        [Fact]
        public void ExportSimple_WithItems_CreatesValidWorksheet()
        {
            var service = new ClosedXmlExcelExportService();
            var items = new List<SampleItem>
            {
                new SampleItem { Sku = "SP-001", Name = "Keyboard", Quantity = 10, Price = 1000000m },
                new SampleItem { Sku = "SP-002", Name = "Mouse", Quantity = 5, Price = 500000m }
            };

            var bytes = service.ExportSimple(items, "Products");

            Assert.NotNull(bytes);
            Assert.NotEmpty(bytes);

            using var stream = new MemoryStream(bytes);
            using var workbook = new XLWorkbook(stream);
            var ws = workbook.Worksheet("Products");

            Assert.Equal("Sku", ws.Cell(1, 1).GetString());
            Assert.Equal("SP-001", ws.Cell(2, 1).GetString());
            Assert.Equal("SP-002", ws.Cell(3, 1).GetString());
        }

        [Fact]
        public void Export_WithBuilderAndAggregation_GeneratesFormulasAndBanner()
        {
            var service = new ClosedXmlExcelExportService();
            var items = new List<SampleItem>
            {
                new SampleItem { Sku = "SP-001", Name = "Keyboard", Quantity = 10, Price = 1000m },
                new SampleItem { Sku = "SP-002", Name = "Mouse", Quantity = 20, Price = 2000m }
            };

            var options = ExcelReportBuilder<SampleItem>.Create("BÁO CÁO TEST")
                .WithSheetName("SanPham")
                .WithTheme(ExcelThemes.EmeraldGreen)
                .IncludeRowNumber()
                .AddColumn(x => x.Sku, c => c.Header("Mã SKU").Center())
                .AddColumn(x => x.Name, c => c.Header("Tên"))
                .AddColumn(x => x.Quantity, c => c.Header("Số lượng").Sum())
                .AddColumn(x => x.Price, c => c.Header("Đơn giá").Average())
                .Build();

            var bytes = service.Export(items, options);

            using var stream = new MemoryStream(bytes);
            using var workbook = new XLWorkbook(stream);
            var ws = workbook.Worksheet("SanPham");

            Assert.Equal("BÁO CÁO TEST", ws.Cell(1, 1).GetString());
            Assert.Equal("STT", ws.Cell(3, 1).GetString());
            Assert.Equal("Mã SKU", ws.Cell(3, 2).GetString());
            Assert.Equal(1, ws.Cell(4, 1).GetValue<int>());
            Assert.Equal(2, ws.Cell(5, 1).GetValue<int>());
            // Row 6 là dòng trống mỏng ngăn cách chống Sort kéo dòng Tổng cộng -> Row 7 là Tổng cộng
            Assert.Equal("Tổng cộng", ws.Cell(7, 1).GetString());
            Assert.Equal("SUM(D4:D5)", ws.Cell(7, 4).FormulaA1);
            Assert.Equal("AVERAGE(E4:E5)", ws.Cell(7, 5).FormulaA1);
        }

        [Fact]
        public void ExportSimple_WithInvalidSheetName_SanitizesAndTruncatesTo31Chars()
        {
            var service = new ClosedXmlExcelExportService();
            var items = new List<SampleItem>
            {
                new SampleItem { Sku = "SP-001", Name = "Keyboard", Quantity = 1, Price = 100m }
            };

            var bytes = service.ExportSimple(items, "Bao/Cao?Danh*Sach:San[Pham]_123456789012345");

            using var stream = new MemoryStream(bytes);
            using var workbook = new XLWorkbook(stream);
            var ws = workbook.Worksheets.First();

            Assert.True(ws.Name.Length <= 31);
            Assert.DoesNotContain("/", ws.Name);
            Assert.DoesNotContain("?", ws.Name);
        }

        [Fact]
        public void ExportWorkbook_WithMultiSheetGroupedHeaderAndFormula_CreatesAllSheetsCorrectly()
        {
            var service = new ClosedXmlExcelExportService();
            var items = new List<SampleItem>
            {
                new SampleItem { Sku = "SP-001", Name = "Keyboard", Quantity = 10, Price = 1000m },
                new SampleItem { Sku = "SP-002", Name = "Mouse", Quantity = 25, Price = 500m }
            };

            var detailOptions = ExcelReportBuilder<SampleItem>.Create("CHI TIẾT")
                .WithSheetName("ChiTiet")
                .IncludeRowNumber()
                .AddColumn(x => x.Sku, c => c.InGroup("THÔNG TIN").Header("SKU"))
                .AddColumn(x => x.Name, c => c.InGroup("THÔNG TIN").Header("Tên"))
                .AddColumn(x => x.Quantity, c => c.InGroup("GIÁ TRỊ").Header("SL").Sum().HighlightWhenLessOrEqual(15))
                .AddColumn(x => x.Price, c => c.InGroup("GIÁ TRỊ").Header("Đơn giá"))
                .AddFormulaColumn("Thành tiền", "=D{row}*E{row}", c => c.InGroup("GIÁ TRỊ").Sum())
                .WithPrintSetup(new ExcelPrintOptions { Landscape = true })
                .WithSignature(new ExcelSignatureOptions
                {
                    DateLocationText = "Hà Nội, ngày 14/12/2026",
                    Signers = new List<SignatureItem>
                    {
                        new SignatureItem { Title = "Người lập" },
                        new SignatureItem { Title = "Giám đốc" }
                    }
                })
                .Build();

            var summaryOptions = new ExcelSummarySheetOptions
            {
                SheetName = "TongQuan",
                Title = "TỔNG QUAN",
                Kpis = new List<ExcelKpiItem>
                {
                    new ExcelKpiItem { Label = "Tổng SL", FormulaA1 = "=SUM(ChiTiet!D5:D6)" }
                }
            };

            var bytes = service.ExportWorkbook(wb => wb
                .AddSummarySheet(summaryOptions)
                .AddSheet(items, detailOptions));

            using var stream = new MemoryStream(bytes);
            using var workbook = new XLWorkbook(stream);

            Assert.Equal(2, workbook.Worksheets.Count);
            var wsSummary = workbook.Worksheet("TongQuan");
            var wsDetail = workbook.Worksheet("ChiTiet");

            Assert.Equal("SUM(ChiTiet!D5:D6)", wsSummary.Cell(4, 2).FormulaA1);
            Assert.Equal("THÔNG TIN", wsDetail.Cell(3, 2).GetString());
            Assert.Equal("GIÁ TRỊ", wsDetail.Cell(3, 4).GetString());
            Assert.Equal("D5*E5", wsDetail.Cell(5, 6).FormulaA1);
            Assert.Equal("SUM(F5:F6)", wsDetail.Cell(8, 6).FormulaA1);
            Assert.Equal(XLPageOrientation.Landscape, wsDetail.PageSetup.PageOrientation);
        }

        [Fact]
        public void Export_WithGroupBy_GeneratesGroupHeadersAndSubtotalFormulas()
        {
            var service = new ClosedXmlExcelExportService();
            var items = new List<SampleItem>
            {
                new SampleItem { Category = "Keyboard", Sku = "KB-01", Name = "Keychron K2", Quantity = 10, Price = 2000m },
                new SampleItem { Category = "Keyboard", Sku = "KB-02", Name = "Keychron Q1", Quantity = 5, Price = 4000m },
                new SampleItem { Category = "Mouse", Sku = "MS-01", Name = "MX Master 3S", Quantity = 20, Price = 2500m }
            };

            var options = ExcelReportBuilder<SampleItem>.Create("BÁO CÁO NHÓM")
                .WithSheetName("TheoNhom")
                .IncludeRowNumber()
                .GroupBy(x => x.Category)
                .AddColumn(x => x.Sku, c => c.Header("SKU"))
                .AddColumn(x => x.Name, c => c.Header("Tên"))
                .AddColumn(x => x.Quantity, c => c.Header("SL").Sum())
                .Build();

            var bytes = service.Export(items, options);

            using var stream = new MemoryStream(bytes);
            using var workbook = new XLWorkbook(stream);
            var ws = workbook.Worksheet("TheoNhom");

            // Row 1: Title, Row 2: Blank, Row 3: Header
            // Row 4: NHÓM: Keyboard, Row 5-6: data, Row 7: Tiểu tổng (Keyboard)
            // Row 8: NHÓM: Mouse, Row 9: data, Row 10: Tiểu tổng (Mouse)
            // Row 11: Tổng cộng
            Assert.Equal("NHÓM: Keyboard", ws.Cell(4, 1).GetString());
            Assert.Equal("SUBTOTAL(9,D5:D6)", ws.Cell(7, 4).FormulaA1);
            Assert.Equal("NHÓM: Mouse", ws.Cell(8, 1).GetString());
            Assert.Equal("SUBTOTAL(9,D9:D9)", ws.Cell(10, 4).FormulaA1);
            // Row 11: dòng trống mỏng ngăn cách, Row 12: Tổng cộng
            Assert.Equal("Tổng cộng", ws.Cell(12, 1).GetString());
            Assert.Equal("SUBTOTAL(9,D4:D10)", ws.Cell(12, 4).FormulaA1);
        }

        [Fact]
        public void Export_WithLogo_EmbedsPictureInWorksheet()
        {
            var service = new ClosedXmlExcelExportService();
            var items = new List<SampleItem>
            {
                new SampleItem { Sku = "SP-001", Name = "Keyboard", Quantity = 10, Price = 1000m }
            };

            // 1x1 transparent PNG hợp lệ
            byte[] tinyPng = Convert.FromBase64String(
                "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNkYAAAAAYAAjCB0C8AAAAASUVORK5CYII=");

            var options = ExcelReportBuilder<SampleItem>.Create("BÁO CÁO CÓ LOGO")
                .WithSheetName("CoLogo")
                .WithLogo(tinyPng, 60, 35)
                .AddColumn(x => x.Sku, c => c.Header("SKU"))
                .AddColumn(x => x.Name, c => c.Header("Tên"))
                .Build();

            var bytes = service.Export(items, options);

            using var stream = new MemoryStream(bytes);
            using var workbook = new XLWorkbook(stream);
            var ws = workbook.Worksheet("CoLogo");

            Assert.Single(ws.Pictures);
        }

        [Fact]
        public void ExportFromTemplate_ReplacesPlaceholdersAndFillsDataSheet()
        {
            var tempTemplatePath = Path.Combine(Path.GetTempPath(), $"template_{Guid.NewGuid():N}.xlsx");
            try
            {
                using (var tpl = new XLWorkbook())
                {
                    var dash = tpl.Worksheets.Add("Dashboard");
                    dash.Cell("A1").Value = "Báo cáo: {{ReportTitle}}";
                    dash.Cell("A2").Value = "{{ReportDate}}";

                    var dataSheet = tpl.Worksheets.Add("Data");
                    dataSheet.Cell("A1").Value = "Sku";
                    dataSheet.Cell("B1").Value = "Name";
                    dataSheet.Cell("C1").Value = "Quantity";
                    dataSheet.Cell("D1").Value = "Price";
                    dataSheet.Cell("E1").Value = "Category";

                    tpl.SaveAs(tempTemplatePath);
                }

                var service = new ClosedXmlExcelExportService();
                var items = new List<SampleItem>
                {
                    new SampleItem { Sku = "SP-001", Name = "Keyboard", Quantity = 10, Price = 1000m, Category = "KB" },
                    new SampleItem { Sku = "SP-002", Name = "Mouse", Quantity = 5, Price = 500m, Category = "MS" }
                };

                var placeholders = new Dictionary<string, object?>
                {
                    ["ReportTitle"] = "DOANH THU Q4",
                    ["ReportDate"] = "14/12/2026"
                };

                var bytes = service.ExportFromTemplate(tempTemplatePath, "Data", items, startRow: 2, placeholders: placeholders);

                using var stream = new MemoryStream(bytes);
                using var workbook = new XLWorkbook(stream);

                var dashOut = workbook.Worksheet("Dashboard");
                var dataOut = workbook.Worksheet("Data");

                Assert.Equal("Báo cáo: DOANH THU Q4", dashOut.Cell("A1").GetString());
                Assert.Equal("14/12/2026", dashOut.Cell("A2").GetString());
                Assert.Equal("SP-001", dataOut.Cell("A2").GetString());
                Assert.Equal("SP-002", dataOut.Cell("A3").GetString());
                Assert.Equal(10, dataOut.Cell("C2").GetValue<int>());
            }
            finally
            {
                if (File.Exists(tempTemplatePath))
                {
                    File.Delete(tempTemplatePath);
                }
            }
        }

        [Fact]
        public void ExportWorkbook_WithDuplicateSheetNamesAndInsertFirst_DeduplicatesAndOrdersCorrectly()
        {
            var service = new ClosedXmlExcelExportService();
            var items = new List<SampleItem>
            {
                new SampleItem { Sku = "SP-001", Name = "Keyboard", Quantity = 10, Price = 1000m }
            };

            var sheetOpt = ExcelReportBuilder<SampleItem>.Create("SHEET")
                .WithSheetName("Report")
                .AddColumn(x => x.Sku, c => c.Header("SKU"))
                .AddColumn(x => x.Quantity, c => c.Header("SL").Sum())
                .Build();

            var bytes = service.ExportWorkbook(wb =>
            {
                wb.AddSheet(items, sheetOpt, out var range1);
                wb.AddSheet(items, sheetOpt, out var range2);

                Assert.Equal("Report", range1.SheetName);
                Assert.Equal("Report_2", range2.SheetName);

                wb.AddSummarySheet(new ExcelSummarySheetOptions
                {
                    SheetName = "TongQuan",
                    Title = "TỔNG QUAN",
                    Kpis = new List<ExcelKpiItem>
                    {
                        new ExcelKpiItem { Label = "Tổng", FormulaA1 = $"=SUM({range1.SheetName}!C{range1.FirstDataRow}:C{range1.LastDataRow})" }
                    }
                }, insertFirst: true);
            });

            using var stream = new MemoryStream(bytes);
            using var workbook = new XLWorkbook(stream);

            Assert.Equal(3, workbook.Worksheets.Count);
            Assert.Equal("TongQuan", workbook.Worksheet(1).Name);
            Assert.Equal("Report", workbook.Worksheet(2).Name);
            Assert.Equal("Report_2", workbook.Worksheet(3).Name);
        }

        [Fact]
        public void ExportWorkbook_WithNamedFormulaPlaceholders_ResolvesDynamicColumnLetters()
        {
            var service = new ClosedXmlExcelExportService();
            var items = new List<SampleItem>
            {
                new SampleItem { Category = "Tech", Sku = "SP-001", Name = "Keyboard", Quantity = 10, Price = 1000m }
            };

            // Chèn thêm cột Category ở đầu để kiểm tra công thức tự động dịch cột
            var options = ExcelReportBuilder<SampleItem>.Create("TEST ĐỘNG")
                .WithSheetName("Dynamic")
                .IncludeRowNumber()
                .AddColumn(x => x.Category, c => c.Header("Danh mục"))
                .AddColumn(x => x.Sku, c => c.Header("SKU"))
                .AddColumn(x => x.Quantity, c => c.Header("SL").Sum())
                .AddColumn(x => x.Price, c => c.Header("Giá"))
                .AddFormulaColumn("Thành tiền", "={Quantity}*{Price}", c => c.Sum())
                .Build();

            SheetRangeInfo? capturedRange = null;
            var bytes = service.ExportWorkbook(wb =>
            {
                wb.AddSheet(items, options, out capturedRange);
            });

            Assert.NotNull(capturedRange);
            Assert.Equal("C", capturedRange!.GetColumnLetter("Sku"));
            Assert.Equal("D", capturedRange.GetColumnLetter("Quantity"));
            Assert.Equal("E", capturedRange.GetColumnLetter("Price"));
            Assert.Equal("F", capturedRange.GetColumnLetter("Thành tiền"));

            using var stream = new MemoryStream(bytes);
            using var workbook = new XLWorkbook(stream);
            var ws = workbook.Worksheet("Dynamic");

            Assert.Equal("D4*E4", ws.Cell(4, 6).FormulaA1);
        }
    }
}
