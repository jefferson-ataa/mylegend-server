using Microsoft.Extensions.Logging;

namespace Game.Server.World;

public sealed class PlayerSaveScheduler(WorldManager world, TimeProvider clock, ILogger<PlayerSaveScheduler> logger)
{
    public static readonly TimeSpan TickInterval = TimeSpan.FromSeconds(30);

    private CancellationTokenSource? _stopping;
    private Task _loop = Task.CompletedTask;

    public void Start()
    {
        _stopping = new CancellationTokenSource();
        _loop = RunAsync(_stopping.Token);
    }

    public async Task StopAsync()
    {
        if (_stopping is null)
        {
            return;
        }

        await _stopping.CancelAsync();
        await _loop;

        _stopping.Dispose();
        _stopping = null;
    }

    private async Task RunAsync(CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(TickInterval, clock);

        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken))
            {
                try
                {
                    var failed = await world.SaveDueAsync(cancellationToken);

                    if (failed > 0)
                    {
                        logger.LogWarning("Periodic save failed for {FailedCount} players, retrying in {Retry}", failed, WorldManager.SaveRetryDelay);
                    }
                }
                catch (Exception exception) when (exception is not OperationCanceledException)
                {
                    logger.LogError(exception, "Periodic save run failed");
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
    }
}
