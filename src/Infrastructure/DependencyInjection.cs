using Application.Common.Interfaces.Auth;
using Application.Common.Interfaces.Excel;
using Domain.Interfaces;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Auth;
using Infrastructure.Persistence.Products;
using Infrastructure.Services.Auth;
using Infrastructure.Services.Excel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddDbContext<AppDbContext>(options =>
                options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));

            services.AddScoped<IUnitOfWork, UnitOfWork>();
            services.AddScoped<IProductRepository, ProductRepository>();
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();

            services.AddScoped<IPasswordHasher, PasswordHasher>();
            services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
            services.AddScoped<IExcelExportService, ClosedXmlExcelExportService>();

            return services;
        }
    }
}
