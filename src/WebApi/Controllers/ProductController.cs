using Application.Common.Interfaces.Products;
using Application.Features.Products.Dto;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebApi.Models;
using WebApi.Services;

namespace WebApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ProductController : ControllerBase
    {
        private readonly IProductService _productService;
        private readonly ProductReportService _reportService;

        public ProductController(IProductService productService, ProductReportService reportService)
        {
            _productService = productService;
            _reportService = reportService;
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
            var file = _reportService.ExportSimple(products);
            return File(file.Content, file.ContentType, file.FileName);
        }

        [HttpGet("export-excel")]
        public async Task<IActionResult> ExportExcel()
        {
            var products = await _productService.GetAllProductsAsync();
            var file = _reportService.ExportStandard(products);
            return File(file.Content, file.ContentType, file.FileName);
        }

        [HttpPost("export-excel/custom")]
        public async Task<IActionResult> ExportCustomExcel([FromBody] ExportProductsRequest request)
        {
            var products = await _productService.GetAllProductsAsync();
            var file = _reportService.ExportCustom(products, request);
            return File(file.Content, file.ContentType, file.FileName);
        }

        [HttpGet("export-excel/advanced")]
        public async Task<IActionResult> ExportAdvancedExcel()
        {
            var products = await _productService.GetAllProductsAsync();
            var file = _reportService.ExportAdvanced(products);
            return File(file.Content, file.ContentType, file.FileName);
        }
    }
}
