using Application.Common.Interfaces.Auth;
using Application.Common.Interfaces.Products;
using Application.Features.Auth;
using Application.Features.Products;
using Microsoft.Extensions.DependencyInjection;

namespace Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            services.AddScoped<IProductService, ProductService>();
            services.AddScoped<IAuthService, AuthService>();
            return services;
        }
    }
}
