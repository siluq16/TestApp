using ClosedXML.Excel;
using ExcelExporter.Abstractions;
using ExcelExporter.Models;
using System.Reflection;

namespace ExcelExporter.Services
{
    public class ClosedXmlExcelExportService : IExcelExportService
    {
        private class ResolvedColumn
        {
            public PropertyInfo Property { get; }
            public ExcelColumnConfig Config { get; }

            public ResolvedColumn(PropertyInfo property, ExcelColumnConfig config)
            {
                Property = property;
                Config = config;
            }
        }

        public byte[] ExportSimple<T>(IEnumerable<T> data, string sheetName = "Sheet1")
        {
            var options = new ExcelReportOptions
            {
                SheetName = sheetName,
                IncludeRowNumber = false
            };
            return Export(data, options);
        }

        public byte[] Export<T>(IEnumerable<T> data, ExcelReportOptions? options = null)
        {
            if (options == null)
            {
                options = new ExcelReportOptions();
            }

            var theme = options.Theme ?? ExcelThemes.OceanBlue;
            var items = data.ToList();

            var columns = ResolveColumns<T>(options);
            if (columns.Count == 0)
            {
                throw new InvalidOperationException($"Không tìm thấy cột hợp lệ nào để xuất cho kiểu {typeof(T).Name}.");
            }

            int totalCols = columns.Count + (options.IncludeRowNumber ? 1 : 0);

            using var workbook = new XLWorkbook();
            var ws = workbook.Worksheets.Add(SanitizeSheetName(options.SheetName));
            ws.Style.Font.FontName = theme.FontFamily;
            ws.Style.Font.FontSize = theme.BodyFontSize;
            ws.ShowGridLines = options.ShowGridLines;

            int currentRow = 1;

            currentRow = RenderBanner(ws, options.Header, theme, totalCols, currentRow);

            int headerRow = currentRow;
            RenderTableHeader(ws, options, columns, theme, headerRow);
            currentRow++;

            int firstDataRow = currentRow;
            currentRow = RenderDataRows(ws, items, options, columns, theme, firstDataRow);
            int lastDataRow = currentRow - 1;

            int tableEndRow = lastDataRow >= firstDataRow ? lastDataRow : headerRow;
            bool hasAggregation = columns.Any(c => c.Config.Aggregation != ExcelAggregationType.None);
            if (hasAggregation && items.Count > 0)
            {
                RenderSummaryRow(ws, options, columns, theme, firstDataRow, lastDataRow, currentRow);
                tableEndRow = currentRow;
            }

            ApplyFinishingTouches(ws, options, columns, theme, headerRow, lastDataRow, tableEndRow, totalCols);

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        private static List<ResolvedColumn> ResolveColumns<T>(ExcelReportOptions options)
        {
            var props = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .ToDictionary(p => p.Name, p => p, StringComparer.OrdinalIgnoreCase);

            if (options.Columns.Count > 0)
            {
                return options.Columns
                    .Where(c => c.IsVisible && props.ContainsKey(c.PropertyName))
                    .OrderBy(c => c.Order)
                    .Select(c => new ResolvedColumn(props[c.PropertyName], c))
                    .ToList();
            }

            var result = new List<ResolvedColumn>();
            int index = 0;

            foreach (var prop in typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                var attr = prop.GetCustomAttribute<ExcelColumnAttribute>();
                if (attr != null && attr.Ignore)
                {
                    continue;
                }

                var config = new ExcelColumnConfig
                {
                    PropertyName = prop.Name,
                    HeaderText = attr?.HeaderText ?? prop.Name,
                    Order = attr?.Order ?? index,
                    Width = attr != null && attr.Width > 0 ? attr.Width : null,
                    NumberFormat = attr?.Format,
                    Alignment = attr?.Alignment ?? ExcelHorizontalAlignment.Auto,
                    Aggregation = attr?.Aggregation ?? ExcelAggregationType.None
                };

                result.Add(new ResolvedColumn(prop, config));
                index++;
            }

            return result.OrderBy(x => x.Config.Order).ToList();
        }

        private static int RenderBanner(
            IXLWorksheet ws,
            ExcelHeaderOptions header,
            ExcelThemeOptions theme,
            int totalCols,
            int startRow)
        {
            int row = startRow;
            bool hasBanner = false;

            if (!string.IsNullOrWhiteSpace(header.Title))
            {
                var titleRange = ws.Range(row, 1, row, totalCols);
                titleRange.Merge();
                titleRange.Value = header.Title;
                titleRange.Style.Font.Bold = true;
                titleRange.Style.Font.FontSize = theme.TitleFontSize;
                titleRange.Style.Font.FontColor = XLColor.FromHtml(theme.TitleTextHex);
                titleRange.Style.Fill.BackgroundColor = XLColor.FromHtml(theme.TitleBackgroundHex);
                titleRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                titleRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                ws.Row(row).Height = 32;
                row++;
                hasBanner = true;
            }

            if (!string.IsNullOrWhiteSpace(header.Subtitle))
            {
                var subRange = ws.Range(row, 1, row, totalCols);
                subRange.Merge();
                subRange.Value = header.Subtitle;
                subRange.Style.Font.Italic = true;
                subRange.Style.Font.FontSize = theme.SubtitleFontSize;
                subRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                subRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                ws.Row(row).Height = 20;
                row++;
                hasBanner = true;
            }

            foreach (var kv in header.Metadata)
            {
                var metaRange = ws.Range(row, 1, row, totalCols);
                metaRange.Merge();
                metaRange.Value = $"{kv.Key}: {kv.Value}";
                metaRange.Style.Font.FontSize = theme.BodyFontSize - 1;
                metaRange.Style.Font.FontColor = XLColor.FromHtml("#555555");
                metaRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
                row++;
                hasBanner = true;
            }

            if (hasBanner)
            {
                row++;
            }

            return row;
        }

        private static void RenderTableHeader(
            IXLWorksheet ws,
            ExcelReportOptions options,
            List<ResolvedColumn> columns,
            ExcelThemeOptions theme,
            int headerRow)
        {
            int colIndex = 1;

            if (options.IncludeRowNumber)
            {
                ws.Cell(headerRow, colIndex).Value = options.RowNumberHeader;
                colIndex++;
            }

            foreach (var col in columns)
            {
                ws.Cell(headerRow, colIndex).Value = col.Config.HeaderText;
                colIndex++;
            }

            int totalCols = colIndex - 1;
            var headerRange = ws.Range(headerRow, 1, headerRow, totalCols);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Font.FontSize = theme.HeaderFontSize;
            headerRange.Style.Font.FontColor = XLColor.FromHtml(theme.HeaderTextHex);
            headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml(theme.HeaderBackgroundHex);
            headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            headerRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            headerRange.Style.Alignment.WrapText = true;
            ws.Row(headerRow).Height = 26;
        }

        private static int RenderDataRows<T>(
            IXLWorksheet ws,
            List<T> items,
            ExcelReportOptions options,
            List<ResolvedColumn> columns,
            ExcelThemeOptions theme,
            int startRow)
        {
            int row = startRow;
            int totalCols = columns.Count + (options.IncludeRowNumber ? 1 : 0);

            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                int colIndex = 1;

                if (options.IncludeRowNumber)
                {
                    var sttCell = ws.Cell(row, colIndex);
                    sttCell.Value = i + 1;
                    sttCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    colIndex++;
                }

                foreach (var col in columns)
                {
                    var cell = ws.Cell(row, colIndex);
                    var rawValue = col.Property.GetValue(item);
                    var finalValue = col.Config.ValueFormatter != null
                        ? col.Config.ValueFormatter(rawValue)
                        : rawValue;

                    SetCellValue(cell, finalValue);

                    if (!string.IsNullOrWhiteSpace(col.Config.NumberFormat))
                    {
                        cell.Style.NumberFormat.Format = col.Config.NumberFormat;
                    }

                    ApplyAlignment(cell, col.Config.Alignment, finalValue);
                    colIndex++;
                }

                if (theme.EnableZebraStriping && i % 2 == 1)
                {
                    ws.Range(row, 1, row, totalCols).Style.Fill.BackgroundColor =
                        XLColor.FromHtml(theme.ZebraRowBackgroundHex);
                }

                ws.Row(row).Height = 21;
                row++;
            }

            return row;
        }

        private static void RenderSummaryRow(
            IXLWorksheet ws,
            ExcelReportOptions options,
            List<ResolvedColumn> columns,
            ExcelThemeOptions theme,
            int firstDataRow,
            int lastDataRow,
            int footerRow)
        {
            int totalCols = columns.Count + (options.IncludeRowNumber ? 1 : 0);
            int colIndex = 1;

            ws.Cell(footerRow, 1).Value = "Tổng cộng";
            if (options.IncludeRowNumber)
            {
                colIndex++;
            }

            foreach (var col in columns)
            {
                if (col.Config.Aggregation != ExcelAggregationType.None)
                {
                    var cell = ws.Cell(footerRow, colIndex);
                    string colLetter = cell.Address.ColumnLetter;
                    string funcName = col.Config.Aggregation switch
                    {
                        ExcelAggregationType.Sum => "SUM",
                        ExcelAggregationType.Average => "AVERAGE",
                        ExcelAggregationType.Count => "COUNTA",
                        ExcelAggregationType.Min => "MIN",
                        ExcelAggregationType.Max => "MAX",
                        _ => "SUM"
                    };

                    cell.FormulaA1 = $"={funcName}({colLetter}{firstDataRow}:{colLetter}{lastDataRow})";

                    if (!string.IsNullOrWhiteSpace(col.Config.NumberFormat))
                    {
                        cell.Style.NumberFormat.Format = col.Config.NumberFormat;
                    }

                    cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                }

                colIndex++;
            }

            var footerRange = ws.Range(footerRow, 1, footerRow, totalCols);
            footerRange.Style.Font.Bold = true;
            footerRange.Style.Font.FontColor = XLColor.FromHtml(theme.FooterTextHex);
            footerRange.Style.Fill.BackgroundColor = XLColor.FromHtml(theme.FooterBackgroundHex);
            footerRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            ws.Row(footerRow).Height = 24;
        }

        private static void ApplyFinishingTouches(
            IXLWorksheet ws,
            ExcelReportOptions options,
            List<ResolvedColumn> columns,
            ExcelThemeOptions theme,
            int headerRow,
            int lastDataRow,
            int tableEndRow,
            int totalCols)
        {
            var tableRange = ws.Range(headerRow, 1, tableEndRow, totalCols);
            var borderColor = XLColor.FromHtml(theme.BorderColorHex);
            tableRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
            tableRange.Style.Border.OutsideBorder = XLBorderStyleValues.Medium;
            tableRange.Style.Border.InsideBorderColor = borderColor;
            tableRange.Style.Border.OutsideBorderColor = borderColor;

            if (options.FreezeHeader)
            {
                ws.SheetView.FreezeRows(headerRow);
            }

            if (options.EnableAutoFilter && lastDataRow >= headerRow)
            {
                ws.Range(headerRow, 1, lastDataRow, totalCols).SetAutoFilter();
            }

            if (options.AutoFitColumns)
            {
                ws.Columns(1, totalCols).AdjustToContents();
            }

            int colIndex = 1;
            if (options.IncludeRowNumber)
            {
                ws.Column(colIndex).Width = 8;
                colIndex++;
            }

            foreach (var col in columns)
            {
                if (col.Config.Width.HasValue)
                {
                    ws.Column(colIndex).Width = col.Config.Width.Value;
                }
                else if (options.AutoFitColumns)
                {
                    ws.Column(colIndex).Width += 3;
                }

                colIndex++;
            }
        }

        private static void ApplyAlignment(IXLCell cell, ExcelHorizontalAlignment alignment, object? value)
        {
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            cell.Style.Alignment.Horizontal = alignment switch
            {
                ExcelHorizontalAlignment.Left => XLAlignmentHorizontalValues.Left,
                ExcelHorizontalAlignment.Center => XLAlignmentHorizontalValues.Center,
                ExcelHorizontalAlignment.Right => XLAlignmentHorizontalValues.Right,
                _ => value is int or long or decimal or double or float
                    ? XLAlignmentHorizontalValues.Right
                    : value is DateTime or DateTimeOffset
                        ? XLAlignmentHorizontalValues.Center
                        : XLAlignmentHorizontalValues.Left
            };
        }

        private static void SetCellValue(IXLCell cell, object? value)
        {
            switch (value)
            {
                case null: cell.Value = Blank.Value; break;
                case string s: cell.Value = s; break;
                case bool b: cell.Value = b; break;
                case DateTime dt: cell.Value = dt; break;
                case DateTimeOffset dto: cell.Value = dto.DateTime; break;
                case TimeSpan ts: cell.Value = ts; break;
                case int i: cell.Value = i; break;
                case long l: cell.Value = l; break;
                case decimal dec: cell.Value = dec; break;
                case double dbl: cell.Value = dbl; break;
                case float flt: cell.Value = flt; break;
                default: cell.Value = value.ToString() ?? string.Empty; break;
            }
        }

        private static string SanitizeSheetName(string name)
        {
            var invalidChars = new[] { '\\', '/', '?', '*', '[', ']', ':' };
            var clean = string.Concat(name.Where(c => !invalidChars.Contains(c))).Trim();
            if (string.IsNullOrEmpty(clean))
            {
                clean = "Report";
            }

            return clean.Length > 31 ? clean.Substring(0, 31) : clean;
        }
    }
}
