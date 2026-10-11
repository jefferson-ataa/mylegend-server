using Game.Server.Players.Storage;

namespace Game.Server.Players.BuildQueue;

public sealed class PlayerBuildQueue(IEnumerable<PlayerBuildQueue.Order> orders) : PlayerComponent
{
    private readonly List<Order> _orders = orders.ToList();

    public IReadOnlyList<Order> All => _orders;

    public void Replace(Order order)
    {
        var index = _orders.FindIndex(existing => existing.Id == order.Id);

        if (index < 0)
        {
            throw new InvalidOperationException($"Build order {order.Id} does not belong to this player");
        }

        if (_orders[index] == order)
        {
            return;
        }

        _orders[index] = order;
        Changed();
    }

    public Order? FindIdle(int orderType, DateTime utcNow) =>
        _orders.Find(order => order.OrderType == orderType && order.RemainingSeconds(utcNow) == 0);

    public sealed record Order(int Id, int OrderId, int OrderType, DateTime BeginTime, int NeedTime)
    {
        public const int Building = 1;
        public const int Technology = 2;

        public int RemainingSeconds(DateTime utcNow) =>
            Math.Max(0, NeedTime - (int)Math.Floor((utcNow - BeginTime).TotalSeconds));
    }
}
