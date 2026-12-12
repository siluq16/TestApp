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
            Assert.Equal("Tổng cộng", ws.Cell(6, 1).GetString());
            Assert.Equal("SUM(D4:D5)", ws.Cell(6, 4).FormulaA1);
            Assert.Equal("AVERAGE(E4:E5)", ws.Cell(6, 5).FormulaA1);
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
    }
}
