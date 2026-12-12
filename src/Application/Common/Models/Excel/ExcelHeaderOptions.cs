using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Common.Models.Excel
{
    public class ExcelHeaderOptions
    {
        public string? Title { get; set; }
        public string? Subtitle { get; set; }
        public Dictionary<string, string> Metadata { get; set; } = new();
    }
}
