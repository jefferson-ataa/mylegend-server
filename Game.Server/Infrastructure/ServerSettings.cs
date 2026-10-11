using System.Net;

namespace Game.Server.Infrastructure;

public sealed class ServerSettings
{
    private const string AddressVariable = "GAME_SERVER_ADDRESS";
    private const string PortVariable = "GAME_SERVER_PORT";
    private const string TransportBufferSizeVariable = "TRANSPORT_BUFFER_SIZE";
    private const string MaxConnectedClientsVariable = "MAX_CONNECTED_CLIENTS";
    private const string FlashPolicyPortVariable = "FLASH_POLICY_PORT";

    private const int DefaultPort = 5004;
    private const int DefaultTransportBufferSize = 4096;
    private const int DefaultMaxConnectedClients = 1000;

    private const int DefaultFlashPolicyPort = 843;

    internal ServerSettings(IPAddress address, int port, int transportBufferSize, int maxConnectedClients, int? flashPolicyPort)
    {
        Address = address;
        Port = port;
        TransportBufferSize = transportBufferSize;
        MaxConnectedClients = maxConnectedClients;
        FlashPolicyPort = flashPolicyPort;
    }

    public IPAddress Address { get; }

    public int Port { get; }

    public int TransportBufferSize { get; }

    public int MaxConnectedClients { get; }

    public int? FlashPolicyPort { get; }

    public static ServerSettings FromEnvironment() =>
        new(
            ParseAddress(Environment.GetEnvironmentVariable(AddressVariable)),
            ParsePort(Environment.GetEnvironmentVariable(PortVariable), PortVariable, DefaultPort),
            ParsePositiveInteger(
                Environment.GetEnvironmentVariable(TransportBufferSizeVariable),
                TransportBufferSizeVariable,
                DefaultTransportBufferSize),
            ParsePositiveInteger(
                Environment.GetEnvironmentVariable(MaxConnectedClientsVariable),
                MaxConnectedClientsVariable,
                DefaultMaxConnectedClients),
            ParseOptionalPort(Environment.GetEnvironmentVariable(FlashPolicyPortVariable), FlashPolicyPortVariable, DefaultFlashPolicyPort));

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

    private static int ParsePort(string? value, string variableName, int defaultValue)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return defaultValue;
        }

        if (!int.TryParse(value, out var port) || port is < IPEndPoint.MinPort + 1 or > IPEndPoint.MaxPort)
        {
            throw new InvalidOperationException(
                $"Environment variable {variableName} is not a valid TCP port: '{value}'");
        }

        return port;
    }

    private static int? ParseOptionalPort(string? value, string variableName, int defaultValue) =>
        value?.Trim() == "0" ? null : ParsePort(value, variableName, defaultValue);

    private static int ParsePositiveInteger(string? value, string variableName, int defaultValue)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return defaultValue;
        }

        if (!int.TryParse(value, out var parsed) || parsed <= 0)
        {
            throw new InvalidOperationException(
                $"Environment variable {variableName} is not a valid positive integer: '{value}'");
        }

        return parsed;
    }
}
