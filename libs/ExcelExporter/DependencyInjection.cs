using ExcelExporter.Abstractions;
using ExcelExporter.Services;
using Microsoft.Extensions.DependencyInjection;

namespace ExcelExporter
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddExcelExporter(this IServiceCollection services)
        {
            services.AddScoped<IExcelExportService, ClosedXmlExcelExportService>();
            return services;
        }
    }
}
