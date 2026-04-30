using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TT.Application.DTOs.Iyzico;
using TT.Application.Services;
using TT.OuterInfrastructure.Services;

namespace TT.OuterInfrastructure.DependencyResolvers
{
    public static class OuterInfraServiceInjection
    {
        public static void AddOuterInfraServices(this IServiceCollection services, IConfiguration configuration)
        {
            services.Configure<IyzicoSettings>(configuration.GetSection("IyzicoSettings"));
            services.PostConfigure<IyzicoSettings>(settings =>
            {
                var apiKey = Environment.GetEnvironmentVariable("IYZICO_API_KEY");
                var secretKey = Environment.GetEnvironmentVariable("IYZICO_SECRET_KEY");
                if (!string.IsNullOrEmpty(apiKey)) settings.ApiKey = apiKey;
                if (!string.IsNullOrEmpty(secretKey)) settings.SecretKey = secretKey;
            });
            services.AddScoped<IIyzicoSubscriptionService, IyzicoSubscriptionService>();
        }
    }
}
