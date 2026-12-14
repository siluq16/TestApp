namespace ExcelExporter.Models
{
    public class ExcelHeaderOptions
    {
        public string? Title { get; set; }
        public string? Subtitle { get; set; }
        public Dictionary<string, string> Metadata { get; set; } = new Dictionary<string, string>();
        public ExcelHorizontalAlignment MetadataAlignment { get; set; } = ExcelHorizontalAlignment.Left;
        public byte[]? LogoBytes { get; set; }
        public int LogoWidthPx { get; set; } = 80;
        public int LogoHeightPx { get; set; } = 45;
    }
}
