namespace Game.Network;

public class BaseServer
{
    private BaseClient[] _clients;

    public BaseServer()
    {
        _clients = new BaseClient[1000];
    }
    
    public virtual Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public virtual Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    
    
}
