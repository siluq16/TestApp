using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Common.Models.Excel
{
    public enum ExcelHorizontalAlignment
    {
        Auto = 0,
        Left = 1,
        Center = 2,
        Right = 3
    }

    public enum ExcelAggregationType
    {
        None = 0,
        Sum = 1,
        Average = 2,
        Count = 3,
        Min = 4,
        Max = 5
    }
}
