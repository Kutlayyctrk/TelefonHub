using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace TT.Validator.DependencyResolvers
{
    public static class ValidatorServiceInjection
    {
        public static void AddValidatorServices(this IServiceCollection services)
        {
            services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());
        }
    }
}
