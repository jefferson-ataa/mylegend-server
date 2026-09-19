using Serilog;

namespace Game.Service.Hosting;

internal sealed class ShutdownSignal : IDisposable
{
    private readonly CancellationTokenSource _source = new();
    private readonly ConsoleCancelEventHandler _cancelKeyHandler;
    private readonly EventHandler _processExitHandler;

    internal ShutdownSignal()
    {
        _cancelKeyHandler = (_, eventArgs) =>
        {
            eventArgs.Cancel = true;
            Log.Information("Shutdown requested via Ctrl+C");
            _source.Cancel();
        };

        _processExitHandler = (_, _) => _source.Cancel();

        Console.CancelKeyPress += _cancelKeyHandler;
        AppDomain.CurrentDomain.ProcessExit += _processExitHandler;
    }

    internal CancellationToken Token => _source.Token;

    internal void Request() => _source.Cancel();

    internal async Task WaitAsync()
    {
        var signal = new TaskCompletionSource();

        using (_source.Token.Register(() => signal.TrySetResult()))
        {
            await signal.Task;
        }
    }

    public void Dispose()
    {
        Console.CancelKeyPress -= _cancelKeyHandler;
        AppDomain.CurrentDomain.ProcessExit -= _processExitHandler;
        _source.Dispose();
    }
}
