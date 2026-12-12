using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Common.Models.Excel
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

        // Cho phép biến đổi giá trị khi xuất (vd: bool -> "Còn hàng" / "Hết hàng")
        public Func<object?, object?>? ValueFormatter { get; set; }
    }
}
