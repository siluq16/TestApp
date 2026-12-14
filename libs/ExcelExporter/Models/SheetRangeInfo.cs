namespace ExcelExporter.Models
{
    public class SheetRangeInfo
    {
        public string SheetName { get; set; } = string.Empty;
        public int HeaderRow { get; set; }
        public int HeaderBottomRow { get; set; }
        public int FirstDataRow { get; set; }
        public int LastDataRow { get; set; }
        public int TotalCols { get; set; }
        public int RowCount { get; set; }
        public Dictionary<string, string> ColumnLetters { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public string GetColumnLetter(string key)
        {
            if (ColumnLetters.TryGetValue(key, out var letter))
            {
                return letter;
            }

            throw new KeyNotFoundException($"Không tìm thấy cột '{key}' trong sheet '{SheetName}'.");
        }
    }
}
