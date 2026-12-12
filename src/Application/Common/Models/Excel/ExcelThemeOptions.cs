using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Common.Models.Excel
{
    public class ExcelThemeOptions
    {
        public string FontFamily { get; set; } = "Calibri";
        public double TitleFontSize { get; set; } = 16;
        public double SubtitleFontSize { get; set; } = 11;
        public double HeaderFontSize { get; set; } = 11;
        public double BodyFontSize { get; set; } = 11;

        public string TitleBackgroundHex { get; set; } = "#1F4E78";
        public string TitleTextHex { get; set; } = "#FFFFFF";

        public string HeaderBackgroundHex { get; set; } = "#2F5597";
        public string HeaderTextHex { get; set; } = "#FFFFFF";

        public bool EnableZebraStriping { get; set; } = true;
        public string ZebraRowBackgroundHex { get; set; } = "#F2F6FC";

        public string BorderColorHex { get; set; } = "#D9D9D9";

        public string FooterBackgroundHex { get; set; } = "#E9EDF4";
        public string FooterTextHex { get; set; } = "#1F4E78";
    }

    public static class ExcelThemes
    {
        public static ExcelThemeOptions OceanBlue => new();

        public static ExcelThemeOptions EmeraldGreen => new()
        {
            TitleBackgroundHex = "#1B5E20",
            TitleTextHex = "#FFFFFF",
            HeaderBackgroundHex = "#2E7D32",
            HeaderTextHex = "#FFFFFF",
            ZebraRowBackgroundHex = "#F1F8E9",
            BorderColorHex = "#C8E6C9",
            FooterBackgroundHex = "#E8F5E9",
            FooterTextHex = "#1B5E20"
        };

        public static ExcelThemeOptions SlateGray => new()
        {
            TitleBackgroundHex = "#263238",
            TitleTextHex = "#FFFFFF",
            HeaderBackgroundHex = "#455A64",
            HeaderTextHex = "#FFFFFF",
            ZebraRowBackgroundHex = "#ECEFF1",
            BorderColorHex = "#CFD8DC",
            FooterBackgroundHex = "#CFD8DC",
            FooterTextHex = "#263238"
        };
    }
}
