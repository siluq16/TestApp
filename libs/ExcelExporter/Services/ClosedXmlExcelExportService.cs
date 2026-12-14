using ClosedXML.Excel;
using ExcelExporter.Abstractions;
using ExcelExporter.Models;
using System.Collections.Concurrent;
using System.Linq.Expressions;
using System.Reflection;

namespace ExcelExporter.Services
{
    public class ClosedXmlExcelExportService : IExcelExportService
    {
        private static readonly ConcurrentDictionary<PropertyInfo, Func<object, object?>> _getterCache
            = new ConcurrentDictionary<PropertyInfo, Func<object, object?>>();

        private class ResolvedColumn
        {
            public Func<object, object?>? Getter { get; }
            public ExcelColumnConfig Config { get; }

            public ResolvedColumn(Func<object, object?>? getter, ExcelColumnConfig config)
            {
                Getter = getter;
                Config = config;
            }
        }

        private class WorkbookComposer : IExcelWorkbookComposer
        {
            private readonly XLWorkbook _workbook;
            private readonly ClosedXmlExcelExportService _service;

            public WorkbookComposer(XLWorkbook workbook, ClosedXmlExcelExportService service)
            {
                _workbook = workbook;
                _service = service;
            }

            public IExcelWorkbookComposer AddSummarySheet(ExcelSummarySheetOptions options, bool insertFirst = false)
            {
                _service.RenderSummarySheet(_workbook, options, insertFirst);
                return this;
            }

            public IExcelWorkbookComposer AddSheet<T>(IEnumerable<T> data, ExcelReportOptions options)
            {
                _service.RenderDataSheet(_workbook, data, options);
                return this;
            }

            public IExcelWorkbookComposer AddSheet<T>(IEnumerable<T> data, ExcelReportOptions options, out SheetRangeInfo rangeInfo)
            {
                rangeInfo = _service.RenderDataSheet(_workbook, data, options);
                return this;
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

            using var workbook = new XLWorkbook();
            RenderDataSheet(workbook, data, options);

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        public byte[] ExportWorkbook(Action<IExcelWorkbookComposer> configure)
        {
            using var workbook = new XLWorkbook();
            var composer = new WorkbookComposer(workbook, this);
            configure(composer);

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        public byte[] ExportFromTemplate<T>(
            string templatePath,
            string dataSheetName,
            IEnumerable<T> data,
            int startRow = 2,
            Dictionary<string, object?>? placeholders = null,
            List<ExcelColumnConfig>? columns = null)
        {
            if (string.IsNullOrWhiteSpace(templatePath) || !File.Exists(templatePath))
            {
                throw new FileNotFoundException("Không tìm thấy file Excel mẫu.", templatePath);
            }

            using var workbook = new XLWorkbook(templatePath);

            // 1. Thay thế các placeholder dạng {{Key}} trên tất cả các sheet trong file mẫu
            if (placeholders != null && placeholders.Count > 0)
            {
                foreach (var sheet in workbook.Worksheets)
                {
                    foreach (var cell in sheet.CellsUsed())
                    {
                        if (cell.DataType != XLDataType.Text)
                        {
                            continue;
                        }

                        var text = cell.GetString();
                        foreach (var kv in placeholders)
                        {
                            var token = "{{" + kv.Key + "}}";
                            if (text == token)
                            {
                                SetCellValue(cell, kv.Value);
                                break;
                            }
                            else if (text.Contains(token, StringComparison.Ordinal))
                            {
                                text = text.Replace(token, kv.Value?.ToString() ?? string.Empty, StringComparison.Ordinal);
                                cell.Value = text;
                            }
                        }
                    }
                }
            }

            // 2. Đổ dữ liệu vào đúng sheet dữ liệu (giữ nguyên toàn bộ Chart / PivotTable / style có sẵn)
            var dataSheet = workbook.Worksheet(dataSheetName);
            var tempOptions = new ExcelReportOptions
            {
                IncludeRowNumber = false,
                Columns = columns ?? new List<ExcelColumnConfig>()
            };
            var resolvedColumns = ResolveColumns<T>(tempOptions);
            var columnLetterMap = BuildColumnLetterMap(resolvedColumns, includeRowNumber: false);

            int row = startRow;
            foreach (var item in data)
            {
                int colIndex = 1;
                foreach (var col in resolvedColumns)
                {
                    var cell = dataSheet.Cell(row, colIndex);
                    if (!string.IsNullOrWhiteSpace(col.Config.FormulaTemplate))
                    {
                        cell.FormulaA1 = ResolveRowFormula(col.Config.FormulaTemplate, row, columnLetterMap);
                    }
                    else
                    {
                        var rawValue = col.Getter!(item!);
                        var finalValue = col.Config.ValueFormatter != null
                            ? col.Config.ValueFormatter(rawValue)
                            : rawValue;
                        SetCellValue(cell, finalValue);
                    }

                    if (!string.IsNullOrWhiteSpace(col.Config.NumberFormat))
                    {
                        cell.Style.NumberFormat.Format = col.Config.NumberFormat;
                    }

                    colIndex++;
                }

                row++;
            }

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        private static Func<object, object?> GetOrCompileGetter(PropertyInfo property)
        {
            return _getterCache.GetOrAdd(property, prop =>
            {
                var instanceParam = Expression.Parameter(typeof(object), "instance");
                var castInstance = Expression.Convert(instanceParam, prop.DeclaringType!);
                var propertyAccess = Expression.Property(castInstance, prop);
                var castResult = Expression.Convert(propertyAccess, typeof(object));
                return Expression.Lambda<Func<object, object?>>(castResult, instanceParam).Compile();
            });
        }

        private SheetRangeInfo RenderDataSheet<T>(XLWorkbook workbook, IEnumerable<T> data, ExcelReportOptions options)
        {
            var theme = options.Theme ?? ExcelThemes.OceanBlue;
            var items = data.ToList();

            var columns = ResolveColumns<T>(options);
            if (columns.Count == 0)
            {
                throw new InvalidOperationException($"Không tìm thấy cột hợp lệ nào để xuất cho kiểu {typeof(T).Name}.");
            }

            int totalCols = columns.Count + (options.IncludeRowNumber ? 1 : 0);
            var columnLetterMap = BuildColumnLetterMap(columns, options.IncludeRowNumber);

            var uniqueSheetName = EnsureUniqueSheetName(workbook, options.SheetName);
            var ws = workbook.Worksheets.Add(uniqueSheetName);
            ws.Style.Font.FontName = theme.FontFamily;
            ws.Style.Font.FontSize = theme.BodyFontSize;
            ws.ShowGridLines = options.ShowGridLines;

            int currentRow = 1;
            currentRow = RenderBanner(ws, options.Header, theme, totalCols, currentRow);

            int headerRow = currentRow;
            int headerBottomRow = RenderMultiLevelHeader(ws, options, columns, theme, headerRow);
            currentRow = headerBottomRow + 1;

            int firstDataRow = currentRow;
            bool hasAggregation = columns.Any(c => c.Config.Aggregation != ExcelAggregationType.None);
            bool isGrouped = false;

            if (!string.IsNullOrWhiteSpace(options.GroupByProperty) && items.Count > 0)
            {
                var groupProp = typeof(T).GetProperty(
                    options.GroupByProperty,
                    BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);

                if (groupProp != null)
                {
                    isGrouped = true;
                    var groupGetter = GetOrCompileGetter(groupProp);
                    currentRow = RenderGroupedDataRows(
                        ws, items, options, columns, theme, firstDataRow, groupGetter, hasAggregation, columnLetterMap);
                }
            }

            if (!isGrouped)
            {
                currentRow = RenderDataRows(ws, items, options, columns, theme, firstDataRow, columnLetterMap);
            }

            int lastDataRow = currentRow - 1;
            int tableEndRow = lastDataRow >= firstDataRow ? lastDataRow : headerBottomRow;
            int? summaryRow = null;

            if (hasAggregation && items.Count > 0)
            {
                // Chừa 1 dòng trống mỏng ngăn cách để khi Sort trên Excel không bị kéo dòng Tổng cộng đi theo
                ws.Row(currentRow).Height = 6;
                currentRow++;

                RenderSummaryRow(ws, options, columns, theme, firstDataRow, lastDataRow, currentRow, isGrouped);
                summaryRow = currentRow;
                tableEndRow = currentRow;
            }

            ApplyFinishingTouches(
                ws, options, columns, theme,
                headerRow, headerBottomRow, firstDataRow, lastDataRow, summaryRow, tableEndRow, totalCols, isGrouped);

            return new SheetRangeInfo
            {
                SheetName = uniqueSheetName,
                HeaderRow = headerRow,
                HeaderBottomRow = headerBottomRow,
                FirstDataRow = firstDataRow,
                LastDataRow = lastDataRow >= firstDataRow ? lastDataRow : firstDataRow,
                TotalCols = totalCols,
                RowCount = items.Count,
                ColumnLetters = columnLetterMap
            };
        }

        private void RenderSummarySheet(XLWorkbook workbook, ExcelSummarySheetOptions options, bool insertFirst)
        {
            var theme = options.Theme ?? ExcelThemes.OceanBlue;
            var uniqueSheetName = EnsureUniqueSheetName(workbook, options.SheetName);
            var ws = workbook.Worksheets.Add(uniqueSheetName);
            if (insertFirst)
            {
                ws.Position = 1;
            }
            ws.Style.Font.FontName = theme.FontFamily;
            ws.Style.Font.FontSize = theme.BodyFontSize;

            int row = 1;

            var titleRange = ws.Range(row, 1, row, 2).Merge();
            titleRange.Value = options.Title;
            titleRange.Style.Font.Bold = true;
            titleRange.Style.Font.FontSize = theme.TitleFontSize;
            titleRange.Style.Font.FontColor = XLColor.FromHtml(theme.TitleTextHex);
            titleRange.Style.Fill.BackgroundColor = XLColor.FromHtml(theme.TitleBackgroundHex);
            titleRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            titleRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            ws.Row(row).Height = 32;
            row++;

            if (!string.IsNullOrWhiteSpace(options.Subtitle))
            {
                var subRange = ws.Range(row, 1, row, 2).Merge();
                subRange.Value = options.Subtitle;
                subRange.Style.Font.Italic = true;
                subRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                ws.Row(row).Height = 20;
                row++;
            }

            row++;

            int headerRow = row;
            ws.Cell(headerRow, 1).Value = "Chỉ tiêu tổng hợp";
            ws.Cell(headerRow, 2).Value = "Giá trị";
            var hRange = ws.Range(headerRow, 1, headerRow, 2);
            hRange.Style.Font.Bold = true;
            hRange.Style.Font.FontColor = XLColor.FromHtml(theme.HeaderTextHex);
            hRange.Style.Fill.BackgroundColor = XLColor.FromHtml(theme.HeaderBackgroundHex);
            hRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            hRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            ws.Row(headerRow).Height = 25;
            row++;

            foreach (var kpi in options.Kpis)
            {
                ws.Cell(row, 1).Value = kpi.Label;
                ws.Cell(row, 1).Style.Font.Bold = true;

                var valCell = ws.Cell(row, 2);
                valCell.FormulaA1 = kpi.FormulaA1;
                valCell.Style.Font.Bold = true;
                valCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                if (!string.IsNullOrWhiteSpace(kpi.NumberFormat))
                {
                    valCell.Style.NumberFormat.Format = kpi.NumberFormat;
                }

                ws.Row(row).Height = 22;
                row++;
            }

            var tableRange = ws.Range(headerRow, 1, row - 1, 2);
            var borderColor = XLColor.FromHtml(theme.BorderColorHex);
            tableRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
            tableRange.Style.Border.OutsideBorder = XLBorderStyleValues.Medium;
            tableRange.Style.Border.InsideBorderColor = borderColor;
            tableRange.Style.Border.OutsideBorderColor = borderColor;

            ws.Column(1).Width = 38;
            ws.Column(2).Width = 26;
        }

        private static List<ResolvedColumn> ResolveColumns<T>(ExcelReportOptions options)
        {
            var props = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .ToDictionary(p => p.Name, p => p, StringComparer.OrdinalIgnoreCase);

            if (options.Columns.Count > 0)
            {
                return options.Columns
                    .Where(c => c.IsVisible && (!string.IsNullOrWhiteSpace(c.FormulaTemplate) || props.ContainsKey(c.PropertyName)))
                    .OrderBy(c => c.Order)
                    .Select(c => new ResolvedColumn(
                        !string.IsNullOrWhiteSpace(c.FormulaTemplate) ? null : GetOrCompileGetter(props[c.PropertyName]),
                        c))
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

                result.Add(new ResolvedColumn(GetOrCompileGetter(prop), config));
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

            var metaAlign = header.MetadataAlignment switch
            {
                ExcelHorizontalAlignment.Right => XLAlignmentHorizontalValues.Right,
                ExcelHorizontalAlignment.Center => XLAlignmentHorizontalValues.Center,
                _ => XLAlignmentHorizontalValues.Left
            };

            foreach (var kv in header.Metadata)
            {
                var metaRange = ws.Range(row, 1, row, totalCols);
                metaRange.Merge();
                metaRange.Value = $"{kv.Key}: {kv.Value}";
                metaRange.Style.Font.FontSize = theme.BodyFontSize - 1;
                metaRange.Style.Font.FontColor = XLColor.FromHtml("#555555");
                metaRange.Style.Alignment.Horizontal = metaAlign;
                row++;
                hasBanner = true;
            }

            if (header.LogoBytes != null && header.LogoBytes.Length > 0)
            {
                using var logoStream = new MemoryStream(header.LogoBytes);
                ws.AddPicture(logoStream)
                    .MoveTo(ws.Cell(startRow, 1), 4, 4)
                    .WithSize(header.LogoWidthPx, header.LogoHeightPx);

                if (ws.Row(startRow).Height < 42)
                {
                    ws.Row(startRow).Height = 42;
                }

                hasBanner = true;
                if (row == startRow)
                {
                    row++;
                }
            }

            if (hasBanner)
            {
                row++;
            }

            return row;
        }

        private static int RenderMultiLevelHeader(
            IXLWorksheet ws,
            ExcelReportOptions options,
            List<ResolvedColumn> columns,
            ExcelThemeOptions theme,
            int headerRow)
        {
            bool hasGroups = columns.Any(c => !string.IsNullOrWhiteSpace(c.Config.GroupHeader));
            if (!hasGroups)
            {
                RenderTableHeader(ws, options, columns, theme, headerRow);
                return headerRow;
            }

            int topRow = headerRow;
            int subRow = headerRow + 1;
            int colIndex = 1;

            if (options.IncludeRowNumber)
            {
                ws.Range(topRow, colIndex, subRow, colIndex).Merge().Value = options.RowNumberHeader;
                colIndex++;
            }

            int i = 0;
            while (i < columns.Count)
            {
                var groupName = columns[i].Config.GroupHeader;
                if (string.IsNullOrWhiteSpace(groupName))
                {
                    ws.Range(topRow, colIndex, subRow, colIndex).Merge().Value = columns[i].Config.HeaderText;
                    colIndex++;
                    i++;
                }
                else
                {
                    int startCol = colIndex;
                    while (i < columns.Count && columns[i].Config.GroupHeader == groupName)
                    {
                        ws.Cell(subRow, colIndex).Value = columns[i].Config.HeaderText;
                        colIndex++;
                        i++;
                    }

                    ws.Range(topRow, startCol, topRow, colIndex - 1).Merge().Value = groupName;
                }
            }

            var headerRange = ws.Range(topRow, 1, subRow, colIndex - 1);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Font.FontSize = theme.HeaderFontSize;
            headerRange.Style.Font.FontColor = XLColor.FromHtml(theme.HeaderTextHex);
            headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml(theme.HeaderBackgroundHex);
            headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            headerRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            headerRange.Style.Alignment.WrapText = true;
            ws.Row(topRow).Height = 24;
            ws.Row(subRow).Height = 24;

            return subRow;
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

        private static int RenderGroupedDataRows<T>(
            IXLWorksheet ws,
            List<T> items,
            ExcelReportOptions options,
            List<ResolvedColumn> columns,
            ExcelThemeOptions theme,
            int startRow,
            Func<object, object?> groupGetter,
            bool hasAggregation,
            Dictionary<string, string> columnLetterMap)
        {
            int row = startRow;
            int totalCols = columns.Count + (options.IncludeRowNumber ? 1 : 0);
            int stt = 1;

            var groups = items.GroupBy(item =>
            {
                var keyVal = groupGetter(item!);
                if (options.GroupLabelFormatter != null)
                {
                    return options.GroupLabelFormatter(keyVal);
                }

                return keyVal?.ToString() ?? "Khác";
            });

            foreach (var group in groups)
            {
                // 1. Dòng tiêu đề nhóm
                var groupHeaderRange = ws.Range(row, 1, row, totalCols).Merge();
                groupHeaderRange.Value = $"NHÓM: {group.Key}";
                groupHeaderRange.Style.Font.Bold = true;
                groupHeaderRange.Style.Font.FontColor = XLColor.FromHtml(theme.FooterTextHex);
                groupHeaderRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#E8EEF5");
                groupHeaderRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
                groupHeaderRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                ws.Row(row).Height = 23;
                row++;

                // 2. Các dòng dữ liệu thuộc nhóm
                int groupStartRow = row;
                int indexInGroup = 0;

                foreach (var item in group)
                {
                    WriteSingleDataRow(ws, item!, row, stt, indexInGroup, options, columns, theme, totalCols, columnLetterMap);
                    stt++;
                    indexInGroup++;
                    row++;
                }

                int groupEndRow = row - 1;

                // 3. Dòng Tiểu tổng nhóm (dùng SUBTOTAL để không bị cộng đúp ở dòng Tổng cộng cuối)
                if (hasAggregation && groupEndRow >= groupStartRow)
                {
                    RenderSubtotalLine(
                        ws, options, columns, theme,
                        $"Tổng {group.Key}",
                        groupStartRow, groupEndRow, row,
                        useSubtotalFormula: true,
                        backgroundHex: "#F5F7FA");
                    row++;
                }
            }

            return row;
        }

        private static int RenderDataRows<T>(
            IXLWorksheet ws,
            List<T> items,
            ExcelReportOptions options,
            List<ResolvedColumn> columns,
            ExcelThemeOptions theme,
            int startRow,
            Dictionary<string, string> columnLetterMap)
        {
            int row = startRow;
            int totalCols = columns.Count + (options.IncludeRowNumber ? 1 : 0);

            for (int i = 0; i < items.Count; i++)
            {
                WriteSingleDataRow(ws, items[i]!, row, i + 1, i, options, columns, theme, totalCols, columnLetterMap);
                row++;
            }

            return row;
        }

        private static void WriteSingleDataRow(
            IXLWorksheet ws,
            object item,
            int row,
            int rowNumber,
            int zebraIndex,
            ExcelReportOptions options,
            List<ResolvedColumn> columns,
            ExcelThemeOptions theme,
            int totalCols,
            Dictionary<string, string> columnLetterMap)
        {
            int colIndex = 1;

            if (options.IncludeRowNumber)
            {
                var sttCell = ws.Cell(row, colIndex);
                sttCell.Value = rowNumber;
                sttCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                colIndex++;
            }

            foreach (var col in columns)
            {
                var cell = ws.Cell(row, colIndex);
                object? finalValue = null;

                if (!string.IsNullOrWhiteSpace(col.Config.FormulaTemplate))
                {
                    cell.FormulaA1 = ResolveRowFormula(col.Config.FormulaTemplate, row, columnLetterMap);
                }
                else
                {
                    var rawValue = col.Getter!(item);
                    finalValue = col.Config.ValueFormatter != null
                        ? col.Config.ValueFormatter(rawValue)
                        : rawValue;

                    SetCellValue(cell, finalValue);
                }

                if (!string.IsNullOrWhiteSpace(col.Config.NumberFormat))
                {
                    cell.Style.NumberFormat.Format = col.Config.NumberFormat;
                }

                ApplyAlignment(cell, col.Config.Alignment, finalValue);
                colIndex++;
            }

            if (theme.EnableZebraStriping && zebraIndex % 2 == 1)
            {
                ws.Range(row, 1, row, totalCols).Style.Fill.BackgroundColor =
                    XLColor.FromHtml(theme.ZebraRowBackgroundHex);
            }

            ws.Row(row).Height = 21;
        }

        private static void RenderSummaryRow(
            IXLWorksheet ws,
            ExcelReportOptions options,
            List<ResolvedColumn> columns,
            ExcelThemeOptions theme,
            int firstDataRow,
            int lastDataRow,
            int footerRow,
            bool isGrouped)
        {
            RenderSubtotalLine(
                ws, options, columns, theme,
                "Tổng cộng",
                firstDataRow, lastDataRow, footerRow,
                useSubtotalFormula: isGrouped,
                backgroundHex: theme.FooterBackgroundHex);
        }

        private static void RenderSubtotalLine(
            IXLWorksheet ws,
            ExcelReportOptions options,
            List<ResolvedColumn> columns,
            ExcelThemeOptions theme,
            string label,
            int fromRow,
            int toRow,
            int targetRow,
            bool useSubtotalFormula,
            string backgroundHex)
        {
            int totalCols = columns.Count + (options.IncludeRowNumber ? 1 : 0);
            int colIndex = 1;

            bool firstColHasFormula = !options.IncludeRowNumber &&
                columns.Count > 0 &&
                columns[0].Config.Aggregation != ExcelAggregationType.None;

            if (!firstColHasFormula)
            {
                ws.Cell(targetRow, 1).Value = label;
            }

            if (options.IncludeRowNumber)
            {
                colIndex++;
            }

            foreach (var col in columns)
            {
                if (col.Config.Aggregation != ExcelAggregationType.None)
                {
                    var cell = ws.Cell(targetRow, colIndex);
                    string colLetter = cell.Address.ColumnLetter;

                    if (useSubtotalFormula)
                    {
                        int subtotalCode = col.Config.Aggregation switch
                        {
                            ExcelAggregationType.Sum => 9,
                            ExcelAggregationType.Average => 1,
                            ExcelAggregationType.Count => 3,
                            ExcelAggregationType.Min => 5,
                            ExcelAggregationType.Max => 4,
                            _ => 9
                        };
                        cell.FormulaA1 = $"=SUBTOTAL({subtotalCode},{colLetter}{fromRow}:{colLetter}{toRow})";
                    }
                    else
                    {
                        string funcName = col.Config.Aggregation switch
                        {
                            ExcelAggregationType.Sum => "SUM",
                            ExcelAggregationType.Average => "AVERAGE",
                            ExcelAggregationType.Count => "COUNTA",
                            ExcelAggregationType.Min => "MIN",
                            ExcelAggregationType.Max => "MAX",
                            _ => "SUM"
                        };
                        cell.FormulaA1 = $"={funcName}({colLetter}{fromRow}:{colLetter}{toRow})";
                    }

                    if (!string.IsNullOrWhiteSpace(col.Config.NumberFormat))
                    {
                        cell.Style.NumberFormat.Format = col.Config.NumberFormat;
                    }

                    cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                }

                colIndex++;
            }

            var lineRange = ws.Range(targetRow, 1, targetRow, totalCols);
            lineRange.Style.Font.Bold = true;
            lineRange.Style.Font.FontColor = XLColor.FromHtml(theme.FooterTextHex);
            lineRange.Style.Fill.BackgroundColor = XLColor.FromHtml(backgroundHex);
            lineRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            ws.Row(targetRow).Height = 24;
        }

        private static void ApplyFinishingTouches(
            IXLWorksheet ws,
            ExcelReportOptions options,
            List<ResolvedColumn> columns,
            ExcelThemeOptions theme,
            int headerRow,
            int headerBottomRow,
            int firstDataRow,
            int lastDataRow,
            int? summaryRow,
            int tableEndRow,
            int totalCols,
            bool isGrouped)
        {
            var borderColor = XLColor.FromHtml(theme.BorderColorHex);

            int dataBlockEndRow = lastDataRow >= firstDataRow ? lastDataRow : headerBottomRow;
            var dataTableRange = ws.Range(headerRow, 1, dataBlockEndRow, totalCols);
            dataTableRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
            dataTableRange.Style.Border.OutsideBorder = XLBorderStyleValues.Medium;
            dataTableRange.Style.Border.InsideBorderColor = borderColor;
            dataTableRange.Style.Border.OutsideBorderColor = borderColor;

            if (summaryRow.HasValue)
            {
                var summaryRange = ws.Range(summaryRow.Value, 1, summaryRow.Value, totalCols);
                summaryRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
                summaryRange.Style.Border.OutsideBorder = XLBorderStyleValues.Medium;
                summaryRange.Style.Border.InsideBorderColor = borderColor;
                summaryRange.Style.Border.OutsideBorderColor = borderColor;
            }

            if (options.FreezeHeader)
            {
                ws.SheetView.FreezeRows(headerBottomRow);
            }

            if (options.EnableAutoFilter && !isGrouped && lastDataRow >= headerBottomRow)
            {
                ws.Range(headerBottomRow, 1, lastDataRow, totalCols).SetAutoFilter();
            }

            // Conditional Formatting
            int cfColIndex = options.IncludeRowNumber ? 2 : 1;
            foreach (var col in columns)
            {
                if (col.Config.ConditionalRules.Count > 0 && lastDataRow >= firstDataRow)
                {
                    var colRange = ws.Range(firstDataRow, cfColIndex, lastDataRow, cfColIndex);
                    foreach (var rule in col.Config.ConditionalRules)
                    {
                        if (rule.Operator == ExcelConditionOperator.LessThanOrEqual && rule.NumericValue.HasValue)
                        {
                            var cf = colRange.AddConditionalFormat().WhenEqualOrLessThan(rule.NumericValue.Value);
                            cf.Fill.SetBackgroundColor(XLColor.FromHtml(rule.BackgroundHex));
                            cf.Font.SetFontColor(XLColor.FromHtml(rule.TextHex));
                            cf.Font.SetBold(rule.Bold);
                        }
                        else if (rule.Operator == ExcelConditionOperator.GreaterThanOrEqual && rule.NumericValue.HasValue)
                        {
                            var cf = colRange.AddConditionalFormat().WhenEqualOrGreaterThan(rule.NumericValue.Value);
                            cf.Fill.SetBackgroundColor(XLColor.FromHtml(rule.BackgroundHex));
                            cf.Font.SetFontColor(XLColor.FromHtml(rule.TextHex));
                            cf.Font.SetBold(rule.Bold);
                        }
                        else if (rule.Operator == ExcelConditionOperator.Equals && !string.IsNullOrWhiteSpace(rule.TextValue))
                        {
                            var cf = colRange.AddConditionalFormat().WhenEquals(rule.TextValue);
                            cf.Fill.SetBackgroundColor(XLColor.FromHtml(rule.BackgroundHex));
                            cf.Font.SetFontColor(XLColor.FromHtml(rule.TextHex));
                            cf.Font.SetBold(rule.Bold);
                        }
                    }
                }

                cfColIndex++;
            }

            // Khối chữ ký cuối báo cáo
            if (options.Signature != null && options.Signature.Signers.Count > 0)
            {
                int signRow = tableEndRow + 2;
                int signerCount = options.Signature.Signers.Count;
                int span = Math.Max(1, totalCols / signerCount);

                if (!string.IsNullOrWhiteSpace(options.Signature.DateLocationText))
                {
                    int dateStartCol = Math.Max(1, totalCols - span + 1);
                    var dateRange = ws.Range(signRow, dateStartCol, signRow, totalCols).Merge();
                    dateRange.Value = options.Signature.DateLocationText;
                    dateRange.Style.Font.Italic = true;
                    dateRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    signRow++;
                }

                for (int s = 0; s < signerCount; s++)
                {
                    int colStart = s * span + 1;
                    int colEnd = (s == signerCount - 1) ? totalCols : Math.Min(totalCols, colStart + span - 1);

                    var tRange = ws.Range(signRow, colStart, signRow, colEnd).Merge();
                    tRange.Value = options.Signature.Signers[s].Title;
                    tRange.Style.Font.Bold = true;
                    tRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                    var nRange = ws.Range(signRow + 1, colStart, signRow + 1, colEnd).Merge();
                    nRange.Value = options.Signature.Signers[s].Note;
                    nRange.Style.Font.Italic = true;
                    nRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                }
            }

            // Độ rộng cột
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

            // Print Setup chuẩn A4
            if (options.PrintOptions != null)
            {
                ws.PageSetup.PaperSize = XLPaperSize.A4Paper;
                ws.PageSetup.PageOrientation = options.PrintOptions.Landscape
                    ? XLPageOrientation.Landscape
                    : XLPageOrientation.Portrait;

                if (options.PrintOptions.FitToOnePageWide)
                {
                    ws.PageSetup.FitToPages(1, 0);
                }

                if (options.PrintOptions.RepeatHeaderRows)
                {
                    ws.PageSetup.SetRowsToRepeatAtTop(headerRow, headerBottomRow);
                }

                if (options.PrintOptions.ShowPageNumbers)
                {
                    ws.PageSetup.Footer.Right.AddText("Trang ");
                    ws.PageSetup.Footer.Right.AddText(XLHFPredefinedText.PageNumber, XLHFOccurrence.AllPages);
                    ws.PageSetup.Footer.Right.AddText(" / ");
                    ws.PageSetup.Footer.Right.AddText(XLHFPredefinedText.NumberOfPages, XLHFOccurrence.AllPages);
                }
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

        private static Dictionary<string, string> BuildColumnLetterMap(List<ResolvedColumn> columns, bool includeRowNumber)
        {
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            int colIndex = includeRowNumber ? 2 : 1;

            foreach (var col in columns)
            {
                var letter = XLHelper.GetColumnLetterFromNumber(colIndex);

                if (!string.IsNullOrWhiteSpace(col.Config.PropertyName))
                {
                    map[col.Config.PropertyName] = letter;
                }

                if (!string.IsNullOrWhiteSpace(col.Config.HeaderText))
                {
                    map[col.Config.HeaderText] = letter;
                }

                colIndex++;
            }

            return map;
        }

        private static string ResolveRowFormula(string template, int row, Dictionary<string, string> columnLetters)
        {
            var formula = template.Replace("{row}", row.ToString(), StringComparison.OrdinalIgnoreCase);

            foreach (var kv in columnLetters)
            {
                var token = "{" + kv.Key + "}";
                if (formula.Contains(token, StringComparison.OrdinalIgnoreCase))
                {
                    formula = formula.Replace(token, $"{kv.Value}{row}", StringComparison.OrdinalIgnoreCase);
                }
            }

            return formula;
        }

        private static string EnsureUniqueSheetName(XLWorkbook workbook, string rawName)
        {
            var baseName = SanitizeSheetName(rawName);
            if (!workbook.Worksheets.Contains(baseName))
            {
                return baseName;
            }

            int suffix = 2;
            while (true)
            {
                var suffixText = $"_{suffix}";
                var maxBaseLen = 31 - suffixText.Length;
                var candidate = (baseName.Length > maxBaseLen ? baseName.Substring(0, maxBaseLen) : baseName) + suffixText;
                if (!workbook.Worksheets.Contains(candidate))
                {
                    return candidate;
                }

                suffix++;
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
