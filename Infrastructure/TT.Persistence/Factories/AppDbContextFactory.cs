using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;
using System.IO;
using TT.Application.Services;
using TT.Persistence.ContextClasses;

namespace TT.Persistence.Factories
{
    public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext(string[] args)
        {
            var uiProjectPath = Path.Combine(Directory.GetCurrentDirectory(), "../../Presentation/TT.UI");

            var configuration = new ConfigurationBuilder()
                .SetBasePath(uiProjectPath)
                .AddJsonFile("appsettings.json", optional: false)
                .AddJsonFile("appsettings.Development.json", optional: true)
                .AddUserSecrets("0b758e9b-e06f-4d2e-a44a-2263b19f27a0", reloadOnChange: false)
                .AddEnvironmentVariables()
                .Build();

            var builder = new DbContextOptionsBuilder<AppDbContext>();
            var connectionString = configuration.GetConnectionString("TTDb")
                                ?? configuration.GetConnectionString("DefaultConnection");

            if (string.IsNullOrWhiteSpace(connectionString) || connectionString.Contains("REPLACE_WITH"))
                throw new InvalidOperationException("Connection string not found. Please set ConnectionStrings:TTDb in user secrets.");

            builder.UseSqlServer(connectionString);

            return new AppDbContext(builder.Options, new DesignTimeTenantResolver());
        }
    }

    public class DesignTimeTenantResolver : ITenantResolver
    {
        public int GetCurrentTenantId() => 0;
    }
}
