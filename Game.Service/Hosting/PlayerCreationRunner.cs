using Game.Database.Configuration;
using Game.Server.Infrastructure;
using Game.Server.Logic.Creation;
using Microsoft.Extensions.DependencyInjection;
using Serilog;

namespace Game.Service.Hosting;

internal static class PlayerCreationRunner
{
    internal static async Task<int> RunAsync(string userName, string nickName, bool newAccount)
    {
        await using var provider = ServiceRegistry.BuildProvider();

        if (provider.GetRequiredService<DatabaseSettings>().UserConnectionString is null)
        {
            Log.Error("{Variable} is not set", DatabaseSettings.UserConnectionStringVariable);
            return 1;
        }

        if (!await TemplateCatalogStartup.LoadAsync(provider, CancellationToken.None))
        {
            Log.Error("The starter kit needs the template catalog");
            return 1;
        }

        await using var scope = provider.CreateAsyncScope();

        var rules = scope.ServiceProvider.GetRequiredService<GameRules>();
        var kit = newAccount ? rules.NewAccountKit : rules.StarterKit;

        var result = await scope.ServiceProvider.GetRequiredService<PlayerCreator>().CreateAsync(userName, nickName, kit, CancellationToken.None);

        if (!result.Succeeded)
        {
            Log.Error("Could not create player '{NickName}' for '{UserName}': {Failure}", nickName, userName, result.Failure);
            return 1;
        }

        Log.Information(
            "Player {PlayerId} ready: use it as the userId of /loginselectlist and /login",
            result.PlayerId);

        return 0;
    }
}
