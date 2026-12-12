using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Features.Products.Dto
{
    public record ProductDto
    {
        public Guid id { get; set; }
        public string? sku { get; set; }
        public string? name { get; set; }
        public string? description { get; set; }
        public int quantity { get; set; }
        public decimal price { get; set; }

    }
}
