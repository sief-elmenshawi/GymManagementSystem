using GymManagementPL;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace GymManagement.Tests.Support;

internal sealed class GymTestAppFactory : WebApplicationFactory<Program>
{
    private readonly Dictionary<string, string?> _settings;

    public GymTestAppFactory(
        string connectionString,
        string databaseName,
        string seedPassword,
        IDictionary<string, string?>? extraSettings = null)
    {
        // WebApplicationFactory applies in-memory settings after Program reads them,
        // so the process environment variable is the reliable override for tests.
        Environment.SetEnvironmentVariable("Localization__DefaultCulture", "en");

        _settings = new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] =
                TestDatabase.ToTestConnectionString(connectionString, databaseName),
            ["SeedUsers:Password"] = seedPassword,
            ["Localization:DefaultCulture"] = "en",
        };

        if (extraSettings is not null)
        {
            foreach (var setting in extraSettings)
            {
                _settings[setting.Key] = setting.Value;
            }
        }
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, configuration) =>
            configuration.AddInMemoryCollection(_settings));
    }
}
