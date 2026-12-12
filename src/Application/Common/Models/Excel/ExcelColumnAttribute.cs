using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Common.Models.Excel
{
    [AttributeUsage(AttributeTargets.Property)]
    public class ExcelColumnAttribute : Attribute
    {
        public string HeaderText { get; }
        public int Order { get; set; } = int.MaxValue;
        public double Width { get; set; } = -1; // -1 nghĩa là tự động AutoFit
        public string? Format { get; set; }
        public ExcelHorizontalAlignment Alignment { get; set; } = ExcelHorizontalAlignment.Auto;
        public ExcelAggregationType Aggregation { get; set; } = ExcelAggregationType.None;
        public bool Ignore { get; set; } = false;

        public ExcelColumnAttribute(string headerText)
        {
            HeaderText = headerText;
        }
    }
}
