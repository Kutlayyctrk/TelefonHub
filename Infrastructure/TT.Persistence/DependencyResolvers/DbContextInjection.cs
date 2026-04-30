using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TT.Persistence.ContextClasses;

namespace TT.Persistence.DependencyResolvers
{
    public static class DbContextInjection
    {
        public static void AddDbContextInjection(this IServiceCollection services, IConfiguration configuration)
        {


            services.AddDbContext<AppDbContext>(x => x.UseSqlServer(configuration.GetConnectionString("TTDb")));

        }
    }
}
