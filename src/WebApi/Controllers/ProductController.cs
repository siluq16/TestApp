using Application.Common.Interfaces.Products;
using Application.Features.Products.Dto;
using ExcelExporter.Abstractions;
using ExcelExporter.Builders;
using ExcelExporter.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebApi.Models;

namespace WebApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ProductController : ControllerBase
    {
        private readonly IProductService _productService;
        private readonly IExcelExportService _excelExportService;

        public ProductController(IProductService productService, IExcelExportService excelExportService)
        {
            _productService = productService;
            _excelExportService = excelExportService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var products = await _productService.GetAllProductsAsync();
            return Ok(products);
        }

        [HttpGet("paged")]
        public async Task<IActionResult> GetPaged([FromQuery] ProductQueryParameters parameters)
        {
            var result = await _productService.GetProductsPagedAsync(parameters);
            return Ok(result);
        }

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetById(Guid id)
        {
            var product = await _productService.GetProductByIdAsync(id);
            return Ok(product);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create([FromBody] CreateProductRequest request)
        {
            var result = await _productService.CreateProductAsync(request);
            return CreatedAtAction(nameof(GetById), new { id = result.id }, result);
        }

        [HttpPut("{id:guid}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Update(Guid id, [FromBody] CreateProductRequest request)
        {
            var result = await _productService.UpdateProductAsync(id, request);
            return Ok(result);
        }

        [HttpGet("export-simple")]
        public async Task<IActionResult> ExportSimple()
        {
            var products = await _productService.GetAllProductsAsync();
            var fileBytes = _excelExportService.ExportSimple(products, "Products");

            const string contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
            return File(fileBytes, contentType, $"Products_Simple_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");
        }

        [HttpGet("export-excel")]
        public async Task<IActionResult> ExportExcel()
        {
            var products = await _productService.GetAllProductsAsync();

            var options = ExcelReportBuilder<ProductDto>.Create("BÁO CÁO DANH SÁCH SẢN PHẨM")
                .WithSheetName("SanPham")
                .WithSubtitle("Hệ thống quản lý TestApp")
                .WithMetadata("Ngày xuất", DateTime.Now.ToString("dd/MM/yyyy HH:mm"))
                .WithTheme(ExcelThemes.OceanBlue)
                .IncludeRowNumber()
                .AddColumn(x => x.sku, c => c.Header("Mã SKU").Center().Width(16))
                .AddColumn(x => x.name, c => c.Header("Tên sản phẩm").Width(30))
                .AddColumn(x => x.description, c => c.Header("Mô tả").Width(35))
                .AddColumn(x => x.quantity, c => c.Header("Số lượng").Format("#,##0").Sum())
                .AddColumn(x => x.price, c => c.Header("Đơn giá (VNĐ)").Format("#,##0 \"₫\"").Average())
                .Build();

            var bytes = _excelExportService.Export(products, options);
            const string contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
            return File(bytes, contentType, $"BaoCao_SanPham_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");
        }

        [HttpPost("export-excel/custom")]
        public async Task<IActionResult> ExportCustomExcel([FromBody] ExportProductsRequest request)
        {
            var products = await _productService.GetAllProductsAsync();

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

            var bytes = _excelExportService.Export(products, options);
            const string contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
            return File(bytes, contentType, $"BaoCao_TuyChinh_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");
        }
    }
}
