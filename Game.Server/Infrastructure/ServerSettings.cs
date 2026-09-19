using System.Net;

namespace Game.Server.Infrastructure;

public sealed class ServerSettings
{
    private const string AddressVariable = "GAME_SERVER_ADDRESS";
    private const string PortVariable = "GAME_SERVER_PORT";
    private const int DefaultPort = 7777;

    private ServerSettings(IPAddress address, int port)
    {
        Address = address;
        Port = port;
    }

    public IPAddress Address { get; }

    public int Port { get; }

    public static ServerSettings FromEnvironment() =>
        new(
            ParseAddress(Environment.GetEnvironmentVariable(AddressVariable)),
            ParsePort(Environment.GetEnvironmentVariable(PortVariable)));

    private static IPAddress ParseAddress(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return IPAddress.Any;
        }

        if (!IPAddress.TryParse(value, out var address))
        {
            throw new InvalidOperationException(
                $"Environment variable {AddressVariable} is not a valid IP address: '{value}'");
        }

        return address;
    }

    private static int ParsePort(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return DefaultPort;
        }

        if (!int.TryParse(value, out var port) || port is < IPEndPoint.MinPort + 1 or > IPEndPoint.MaxPort)
        {
            throw new InvalidOperationException(
                $"Environment variable {PortVariable} is not a valid TCP port: '{value}'");
        }

        return port;
    }
}
