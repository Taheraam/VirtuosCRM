using Connector.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

var configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: true)
    .AddEnvironmentVariables()
    .Build();

var crmBaseUrl = GetArgValue(args, "--crm-url")
    ?? configuration["CrmApi:BaseUrl"]
    ?? "http://localhost:5080";

var externalUrl = GetArgValue(args, "--source-url")
    ?? configuration["ExternalApi:UsersUrl"]
    ?? "https://jsonplaceholder.typicode.com/users";

int? limit = int.TryParse(GetArgValue(args, "--limit"), out var parsedLimit) ? parsedLimit : null;

var services = new ServiceCollection();
services.AddLogging(b => b.AddSimpleConsole(o =>
{
    o.SingleLine = true;
    o.TimestampFormat = "HH:mm:ss ";
}));

services.AddHttpClient<ExternalUsersClient>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(15);
});

services.AddHttpClient<CrmSyncService>(client =>
{
    client.BaseAddress = new Uri(crmBaseUrl.TrimEnd('/') + "/");
    client.Timeout = TimeSpan.FromSeconds(15);
});

await using var provider = services.BuildServiceProvider();
var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger("Connector");
var syncService = provider.GetRequiredService<CrmSyncService>();

try
{
    var summary = await syncService.SyncUsersAsync(externalUrl, limit);
    logger.LogInformation("Connector finished: {Message}", summary.Message);
    return 0;
}
catch (Exception ex)
{
    logger.LogError(ex, "Connector sync failed. Is CrmApi running at {BaseUrl}?", crmBaseUrl);
    return 1;
}

static string? GetArgValue(string[] args, string flag)
{
    for (var i = 0; i < args.Length - 1; i++)
    {
        if (args[i].Equals(flag, StringComparison.OrdinalIgnoreCase))
        {
            return args[i + 1];
        }
    }
    return null;
}
