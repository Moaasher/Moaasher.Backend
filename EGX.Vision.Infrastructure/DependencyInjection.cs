using EGX.Vision.Application.Common.Interfaces;
using EGX.Vision.Infrastructure.MarketData.Importers;
using Microsoft.Extensions.DependencyInjection;

namespace EGX.Vision.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services)
    {
        services.AddScoped<IPriceImporter, CsvPriceImporter>();

        return services;
    }
}