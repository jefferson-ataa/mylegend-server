using Game.Server.Enums;

namespace Game.Server.GameObjects;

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

    public void Add(Order order)
    {
        if (_orders.Exists(existing => existing.Id == order.Id))
        {
            throw new InvalidOperationException($"Build order {order.Id} already belongs to this player");
        }

        _orders.Add(order);
    }

    public Order? FindIdle(BuildOrderType orderType, DateTime utcNow) =>
        _orders.Find(order => order.OrderType == (int)orderType && order.RemainingSeconds(utcNow) == 0);

    public sealed record Order(int Id, int OrderId, int OrderType, DateTime BeginTime, int NeedTime)
    {
        public int RemainingSeconds(DateTime utcNow) =>
            Math.Max(0, NeedTime - (int)Math.Floor((utcNow - BeginTime).TotalSeconds));
    }
}
