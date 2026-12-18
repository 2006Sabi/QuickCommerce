using Microsoft.Extensions.Configuration;
using QuickCommerceApp.Exceptions;

namespace QuickCommerceApp.Util
{
    public static class DbPropertyReader
    {
        private static IConfigurationRoot BuildConfiguration()
        {
            string basePath = AppContext.BaseDirectory;
            string configPath = Path.Combine(basePath, "appsettings.json");
            if (!File.Exists(configPath))
            {
                basePath = Directory.GetCurrentDirectory();
            }

            return new ConfigurationBuilder()
                .SetBasePath(basePath)
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
                .Build();
        }

        public static string GetConnectionString()
        {
            IConfigurationRoot configuration = BuildConfiguration();
            string? connectionString = configuration.GetConnectionString("QuickCommerce");

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new QuickCommerceException(
                    "ConnectionStrings:QuickCommerce is missing or empty in appsettings.json.");
            }

            return connectionString;
        }

        public static int GetCommandTimeoutSeconds()
        {
            IConfigurationRoot configuration = BuildConfiguration();
            string? timeoutText = configuration["QuickCommerce:CommandTimeoutSeconds"];

            if (int.TryParse(timeoutText, out int seconds) && seconds > 0)
            {
                return seconds;
            }

            return 30;
        }
    }
}
