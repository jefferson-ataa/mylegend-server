using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using Game.Database.Users;
using Game.Database.Users.Entities;
using Game.TestClient;
using Microsoft.EntityFrameworkCore;

var options = Options.Parse(args);

if (options is null)
{
    Console.Error.WriteLine("""
        Usage: Game.TestClient --player <id> [--key <32 hex> | --new-session] [--host 127.0.0.1] [--port 5004]
                               [--script <file>] [--quiet-ms 800] [--env Game.Service/.env]

        Script lines: "<code> [json body]"; "#" starts a comment; "wait <ms>" waits for more packets.
        Example: 8224 {"Castle":true,"Bag":true,"Leed":true}
        --new-session writes a 5-minute LoginSession for the player with USER_DATABASE_CONNECTION_STRING.
        """);

    return 2;
}

if (File.Exists(options.EnvFile))
{
    DotNetEnv.Env.Load(options.EnvFile);
}

var key = options.Key ?? await CreateSessionAsync(options.PlayerId);
using var cancel = new CancellationTokenSource(TimeSpan.FromMinutes(5));
await using var client = new HeadlessClient();
var count = 0;

await client.ConnectAsync(new IPEndPoint(IPAddress.Parse(options.Host), options.Port), cancel.Token);
await client.LoginAsync(options.PlayerId, key, cancel.Token);
Print(await client.ReceiveAsync(options.Quiet, cancel.Token));

foreach (var line in options.ScriptFile is null ? [] : await File.ReadAllLinesAsync(options.ScriptFile, cancel.Token))
{
    var text = line.Trim();

    if (text.Length == 0 || text.StartsWith('#'))
    {
        continue;
    }

    var space = text.IndexOf(' ');
    var head = space < 0 ? text : text[..space];
    var rest = space < 0 ? "" : text[(space + 1)..];

    if (head == "wait")
    {
        Print(await client.ReceiveAsync(TimeSpan.FromMilliseconds(int.Parse(rest, CultureInfo.InvariantCulture)), cancel.Token));
        continue;
    }

    var code = ushort.Parse(head, CultureInfo.InvariantCulture);
    Console.WriteLine($"C>S {code} {rest}");
    await client.SendJsonAsync(code, rest, cancel.Token);
    Print(await client.ReceiveAsync(options.Quiet, cancel.Token));
}

return 0;

void Print(IEnumerable<ReceivedPacket> packets)
{
    foreach (var packet in packets)
    {
        Console.WriteLine($"#{++count} S>C {packet.Code} {packet.Name} {packet.Body.Length} bytes");

        if (packet.Json is not null)
        {
            Console.WriteLine($"    {packet.Json}");
        }
    }
}

static async Task<string> CreateSessionAsync(int playerId)
{
    var connectionString = Environment.GetEnvironmentVariable("USER_DATABASE_CONNECTION_STRING");

    if (string.IsNullOrWhiteSpace(connectionString))
    {
        throw new InvalidOperationException("USER_DATABASE_CONNECTION_STRING is not set; pass --key or an --env file");
    }

    var key = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16));
    await using var database = new UserDbContext(new DbContextOptionsBuilder<UserDbContext>().UseSqlServer(connectionString).Options);

    await database.LoginSessions.Where(session => session.PlayerId == playerId).ExecuteDeleteAsync();
    database.LoginSessions.Add(new LoginSession { PlayerId = playerId, KeyHash = key, ExpiresAt = DateTime.UtcNow.AddMinutes(5) });
    await database.SaveChangesAsync();

    return key;
}

internal sealed record Options(int PlayerId, string? Key, string Host, int Port, string? ScriptFile, TimeSpan Quiet, string EnvFile)
{
    public static Options? Parse(string[] args)
    {
        var values = new Dictionary<string, string>();

        for (var index = 0; index < args.Length; index++)
        {
            if (!args[index].StartsWith("--", StringComparison.Ordinal))
            {
                return null;
            }

            var name = args[index][2..];
            values[name] = name == "new-session" ? "" : index + 1 < args.Length ? args[++index] : "";
        }

        if (!values.TryGetValue("player", out var player) || !int.TryParse(player, out var playerId)
            || (values.ContainsKey("key") == values.ContainsKey("new-session")))
        {
            return null;
        }

        return new Options(
            playerId,
            values.GetValueOrDefault("key"),
            values.GetValueOrDefault("host", "127.0.0.1"),
            int.Parse(values.GetValueOrDefault("port", "5004"), CultureInfo.InvariantCulture),
            values.GetValueOrDefault("script"),
            TimeSpan.FromMilliseconds(int.Parse(values.GetValueOrDefault("quiet-ms", "800"), CultureInfo.InvariantCulture)),
            values.GetValueOrDefault("env", Path.Combine("Game.Service", ".env")));
    }
}
