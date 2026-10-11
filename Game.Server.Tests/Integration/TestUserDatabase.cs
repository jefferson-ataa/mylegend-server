using Game.Database.Templates;
using Game.Database.Templates.Entities;
using Game.Database.Users;
using Game.Server.Players.Authentication;
using Game.Server.Players.Creation;
using Game.Server.Players.Storage;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Game.Server.Tests.Integration;

internal sealed class TestUserDatabase : IAsyncDisposable
{
    public const string ConnectionStringVariable = "TEST_SQLSERVER_CONNECTION_STRING";

    private TestUserDatabase(ServiceProvider services) => Services = services;

    public ServiceProvider Services { get; }

    public PlayerLoadPipeline Loads => Services.GetRequiredService<PlayerLoadPipeline>();

    public PlayerSavePipeline Saves => Services.GetRequiredService<PlayerSavePipeline>();

    public static async Task<TestUserDatabase> CreateAsync(bool trustLogin = false)
    {
        var connectionString = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable(ConnectionStringVariable))
        {
            InitialCatalog = $"Db_Wartune_User_Test_{Guid.NewGuid():N}",
        }.ConnectionString;

        var services = new ServiceCollection()
            .AddLogging()
            .AddDbContext<UserDbContext>(options => options.UseSqlServer(connectionString))
            .AddSingleton(TimeProvider.System)
            .AddSingleton(StarterTemplates())
            .AddSingleton(new AuthenticationSettings(trustLogin))
            .AddSingleton<PlayerLoadPipeline>()
            .AddSingleton<PlayerSavePipeline>()
            .AddScoped<PlayerCreator>()
            .AddScoped<LoginAuthenticator>()
            .BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });

        await using (var scope = services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<UserDbContext>().Database.MigrateAsync();
        }

        return new TestUserDatabase(services);
    }

    public async Task<int> CreatePlayerAsync(string nickName)
    {
        await using var scope = Services.CreateAsyncScope();

        var result = await scope.ServiceProvider.GetRequiredService<PlayerCreator>().CreateAsync(nickName.ToLowerInvariant(), nickName, CancellationToken.None);

        return result.Succeeded ? result.PlayerId : throw new InvalidOperationException($"Could not create {nickName}: {result.Failure}");
    }

    public async Task<TResult> WithDatabaseAsync<TResult>(Func<UserDbContext, Task<TResult>> action)
    {
        await using var scope = Services.CreateAsyncScope();

        return await action(scope.ServiceProvider.GetRequiredService<UserDbContext>());
    }

    public async Task<bool> AuthenticateAsync(int playerId, string? key)
    {
        await using var scope = Services.CreateAsyncScope();

        return await scope.ServiceProvider.GetRequiredService<LoginAuthenticator>().AuthenticateAsync(playerId, key, CancellationToken.None);
    }

    public async ValueTask DisposeAsync()
    {
        await using (var scope = Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<UserDbContext>().Database.EnsureDeletedAsync();
        }

        await Services.DisposeAsync();
    }

    private static TemplateCatalog StarterTemplates()
    {
        using var context = new TemplateDbContext(new DbContextOptionsBuilder<TemplateDbContext>()
            .UseSqlServer("Server=model-only;Database=model-only;")
            .Options);

        var buildings = StarterKit.Buildings
            .Select((building, index) => (object)new BuildingTempInfo { RowNumber = index + 1, TemplateId = building.TemplateId })
            .ToList();

        var catalog = new TemplateCatalog();
        catalog.Load(context.Model, TemplateTables.All.ToDictionary(
            table => table.EntityType,
            table => table.EntityType == typeof(BuildingTempInfo) ? buildings : (IReadOnlyList<object>)[]));

        return catalog;
    }
}
