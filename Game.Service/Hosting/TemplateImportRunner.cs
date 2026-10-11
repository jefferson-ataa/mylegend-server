using Game.Database.Configuration;
using Game.Database.Templates;
using Game.Database.Templates.Import;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Serilog;

namespace Game.Service.Hosting;

internal static class TemplateImportRunner
{
    internal static async Task<int> RunAsync(string directory)
    {
        if (!File.Exists(Path.Combine(directory, "manifest.json")))
        {
            Log.Error("{Directory} has no manifest.json - point --import-templates at the split tempinfos folder", directory);
            return 1;
        }

        await using var provider = ServiceRegistry.BuildProvider();

        if (provider.GetRequiredService<DatabaseSettings>().TemplateConnectionString is null)
        {
            Log.Error("{Variable} is not set", DatabaseSettings.TemplateConnectionStringVariable);
            return 1;
        }

        await using var scope = provider.CreateAsyncScope();

        var context = scope.ServiceProvider.GetRequiredService<TemplateDbContext>();

        Log.Information("Applying template database migrations");
        await context.Database.MigrateAsync();

        var imported = await scope.ServiceProvider.GetRequiredService<TemplateImporter>().ImportAsync(directory, CancellationToken.None);

        Log.Information(
            "Imported {RowCount} rows into {TableCount} template tables",
            imported.Values.Sum(),
            imported.Count);

        return 0;
    }

    internal static async Task<int> RunNewbieAsync(string file)
    {
        if (!File.Exists(file))
        {
            Log.Error("{File} does not exist - point --import-newbie at the decompressed newbie.xml", file);
            return 1;
        }

        await using var provider = ServiceRegistry.BuildProvider();

        if (provider.GetRequiredService<DatabaseSettings>().TemplateConnectionString is null)
        {
            Log.Error("{Variable} is not set", DatabaseSettings.TemplateConnectionStringVariable);
            return 1;
        }

        await using var scope = provider.CreateAsyncScope();

        var context = scope.ServiceProvider.GetRequiredService<TemplateDbContext>();

        Log.Information("Applying template database migrations");
        await context.Database.MigrateAsync();

        await scope.ServiceProvider.GetRequiredService<NewbieImporter>().ImportAsync(file, CancellationToken.None);

        return 0;
    }
}
