namespace Game.Network.Clients;

public sealed class ClientPool(int capacity)
{
    private readonly BaseClient?[] _clients = new BaseClient?[capacity];
    private readonly Lock _gate = new();

    public BaseClient? TryAdd(Func<BaseClient> clientFactory)
    {
        lock (_gate)
        {
            for (var index = 0; index < _clients.Length; index++)
            {
                if (_clients[index] is not null)
                {
                    continue;
                }

                var client = clientFactory();

                _clients[index] = client;

                return client;
            }
        }

        return null;
    }

    public bool Remove(Guid id)
    {
        lock (_gate)
        {
            for (var index = 0; index < _clients.Length; index++)
            {
                if (_clients[index]?.Id != id)
                {
                    continue;
                }

                _clients[index] = null;

                return true;
            }
        }

        return false;
    }

    public BaseClient[] Snapshot()
    {
        lock (_gate)
        {
            return _clients.OfType<BaseClient>().ToArray();
        }
    }

    public BaseClient? Find(Guid id)
    {
        lock (_gate)
        {
            return _clients.FirstOrDefault(client => client?.Id == id);
        }
    }
}
