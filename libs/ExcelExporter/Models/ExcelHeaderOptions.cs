namespace ExcelExporter.Models
{
    public class ExcelHeaderOptions
    {
        public string? Title { get; set; }
        public string? Subtitle { get; set; }
        public Dictionary<string, string> Metadata { get; set; } = new Dictionary<string, string>();
    }
}
