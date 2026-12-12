using ExcelExporter.Models;
using System.Linq.Expressions;

namespace ExcelExporter.Builders
{
    public class ExcelReportBuilder<T>
    {
        private readonly ExcelReportOptions _options = new ExcelReportOptions();
        private int _nextOrder = 0;

        private ExcelReportBuilder(string? title)
        {
            _options.Header.Title = title;
        }

        public static ExcelReportBuilder<T> Create(string? title = null)
        {
            return new ExcelReportBuilder<T>(title);
        }

        public ExcelReportBuilder<T> WithSheetName(string sheetName)
        {
            _options.SheetName = sheetName;
            return this;
        }

        public ExcelReportBuilder<T> WithSubtitle(string subtitle)
        {
            _options.Header.Subtitle = subtitle;
            return this;
        }

        public ExcelReportBuilder<T> WithMetadata(string key, string value)
        {
            _options.Header.Metadata[key] = value;
            return this;
        }

        public ExcelReportBuilder<T> WithTheme(ExcelThemeOptions theme)
        {
            _options.Theme = theme;
            return this;
        }

        public ExcelReportBuilder<T> IncludeRowNumber(bool include = true, string header = "STT")
        {
            _options.IncludeRowNumber = include;
            _options.RowNumberHeader = header;
            return this;
        }

        public ExcelReportBuilder<T> FreezeHeader(bool freeze = true)
        {
            _options.FreezeHeader = freeze;
            return this;
        }

        public ExcelReportBuilder<T> AddColumn<TProp>(
            Expression<Func<T, TProp>> propertySelector,
            Action<ExcelColumnBuilder>? configure = null)
        {
            var propName = ExtractPropertyName(propertySelector);
            var config = new ExcelColumnConfig
            {
                PropertyName = propName,
                HeaderText = propName,
                Order = _nextOrder++
            };

            var colBuilder = new ExcelColumnBuilder(config);
            if (configure != null)
            {
                configure(colBuilder);
            }

            _options.Columns.Add(config);
            return this;
        }

        public ExcelReportOptions Build()
        {
            return _options;
        }

        private static string ExtractPropertyName<TProp>(Expression<Func<T, TProp>> expression)
        {
            if (expression.Body is MemberExpression member)
            {
                return member.Member.Name;
            }

            if (expression.Body is UnaryExpression unary && unary.Operand is MemberExpression unaryMember)
            {
                return unaryMember.Member.Name;
            }

            throw new ArgumentException("Biểu thức phải trỏ tới một property hợp lệ.", nameof(expression));
        }
    }

    public class ExcelColumnBuilder
    {
        private readonly ExcelColumnConfig _config;

        internal ExcelColumnBuilder(ExcelColumnConfig config)
        {
            _config = config;
        }

        public ExcelColumnBuilder Header(string text) { _config.HeaderText = text; return this; }
        public ExcelColumnBuilder Width(double width) { _config.Width = width; return this; }
        public ExcelColumnBuilder Format(string format) { _config.NumberFormat = format; return this; }
        public ExcelColumnBuilder Left() { _config.Alignment = ExcelHorizontalAlignment.Left; return this; }
        public ExcelColumnBuilder Center() { _config.Alignment = ExcelHorizontalAlignment.Center; return this; }
        public ExcelColumnBuilder Right() { _config.Alignment = ExcelHorizontalAlignment.Right; return this; }
        public ExcelColumnBuilder Sum() { _config.Aggregation = ExcelAggregationType.Sum; return this; }
        public ExcelColumnBuilder Average() { _config.Aggregation = ExcelAggregationType.Average; return this; }
        public ExcelColumnBuilder Count() { _config.Aggregation = ExcelAggregationType.Count; return this; }
        public ExcelColumnBuilder Formatter(Func<object?, object?> fn) { _config.ValueFormatter = fn; return this; }
    }
}
