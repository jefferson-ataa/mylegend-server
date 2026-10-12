using Game.Server.Enums;

namespace Game.Server.GameObjects;

public sealed class PlayerItems(IEnumerable<PlayerItems.Item> items) : PlayerComponent
{
    private readonly List<Item> _items = items.ToList();

    public IReadOnlyList<Item> All => _items;

    public int FreeCount(BagType bagType, int size) =>
        size - _items.Count(item => item.BagType == (int)bagType && item.ObjectId == 0 && item.Pos >= 0 && item.Pos < size);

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

    public Item? At(int bagType, int objectId, int pos) =>
        _items.Find(item => item.BagType == bagType && item.ObjectId == objectId && item.Pos == pos);

    public Item Move(int itemId, int bagType, int objectId, int pos)
    {
        var index = _items.FindIndex(item => item.Id == itemId);
        var moved = _items[index] with { BagType = bagType, ObjectId = objectId, Pos = pos };
        _items[index] = moved;
        Changed();

        return moved;
    }

    public void Add(Item item)
    {
        _items.Add(item);
        Changed();
    }

    public sealed record Item(int Id, int TemplateId, int BagType, int ObjectId, int Pos, int Count, bool Bind, int RandomSkill1);
}
