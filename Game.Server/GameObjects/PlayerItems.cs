using Game.Server.Enums;

namespace Game.Server.GameObjects;

public sealed class PlayerItems(IEnumerable<PlayerItems.Item> items) : PlayerComponent
{
    private readonly List<Item> _items = items.ToList();

    public IReadOnlyList<Item> All => _items;

    public int? FreePosition(BagType bagType, int size)
    {
        var taken = _items.Where(item => item.BagType == (int)bagType && item.ObjectId == 0).Select(item => item.Pos).ToHashSet();

        for (var pos = 0; pos < size; pos++)
        {
            if (!taken.Contains(pos))
            {
                return pos;
            }
        }

        return null;
    }

    public void Add(Item item)
    {
        _items.Add(item);
        Changed();
    }

    public sealed record Item(int Id, int TemplateId, int BagType, int ObjectId, int Pos, int Count, bool Bind, int RandomSkill1);
}
