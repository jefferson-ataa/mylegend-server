using System.Diagnostics;
using Game.Database.Configuration;
using Game.Database.Templates;
using Microsoft.Extensions.DependencyInjection;
using Serilog;

namespace Game.Service.Hosting;

internal static class TemplateCatalogStartup
{
    internal static async Task<bool> LoadAsync(IServiceProvider provider, CancellationToken cancellationToken)
    {
        if (provider.GetRequiredService<DatabaseSettings>().TemplateConnectionString is null)
        {
            Log.Warning("{Variable} is not set - the template catalog stays empty", DatabaseSettings.TemplateConnectionStringVariable);
            return false;
        }

        var stopwatch = Stopwatch.StartNew();
        var catalog = provider.GetRequiredService<TemplateCatalog>();

        await using (var scope = provider.CreateAsyncScope())
        {
            await catalog.LoadAsync(scope.ServiceProvider.GetRequiredService<TemplateDbContext>(), cancellationToken);
        }

        if (catalog.RowCount == 0)
        {
            Log.Warning("The template database is empty - run --import-templates first");
            return false;
        }

        Log.Information(
            "Loaded {RowCount} templates from {TableCount} tables in {Elapsed} ms",
            catalog.RowCount,
            TemplateTables.All.Count,
            stopwatch.ElapsedMilliseconds);

        return true;
    }
}
