using Game.Server.Enums;

namespace Game.Server.GameObjects;

public sealed class PlayerItems(IEnumerable<PlayerItems.Item> items) : PlayerComponent
{
    private readonly List<Item> _items = items.ToList();
    private readonly HashSet<int> _removed = [];

    public IReadOnlyList<Item> All => _items;

    public IReadOnlyCollection<int> Removed => _removed;

    public int CountInBag(int templateId) =>
        _items.Where(item => item.BagType == (int)BagType.General && item.ObjectId == 0 && item.TemplateId == templateId).Sum(item => item.Count);

    public IReadOnlyList<(Item Taken, Item? Left)> TakeFromBag(int templateId, int count)
    {
        var taken = new List<(Item, Item?)>();

        foreach (var item in _items.Where(item => item.BagType == (int)BagType.General && item.ObjectId == 0 && item.TemplateId == templateId).OrderBy(item => item.Pos).ToList())
        {
            if (count <= 0)
            {
                break;
            }

            var used = Math.Min(count, item.Count);
            taken.Add((item, Consume(item.Id, used)));
            count -= used;
        }

        return taken;
    }

    public (IReadOnlyList<Item> Stacked, int Left) AddToStacks(int templateId, int count, int maxCount)
    {
        var stacked = new List<Item>();

        for (var index = 0; index < _items.Count && count > 0; index++)
        {
            var item = _items[index];

            if (item.BagType != (int)BagType.General || item.ObjectId != 0 || item.TemplateId != templateId || item.Count >= maxCount)
            {
                continue;
            }

            var added = Math.Min(count, maxCount - item.Count);
            _items[index] = item with { Count = item.Count + added };
            stacked.Add(_items[index]);
            count -= added;
        }

        if (stacked.Count > 0)
        {
            Changed();
        }

        return (stacked, count);
    }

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

    public Item? Consume(int itemId, int count)
    {
        var index = _items.FindIndex(item => item.Id == itemId);
        var left = _items[index] with { Count = _items[index].Count - count };

        if (left.Count > 0)
        {
            _items[index] = left;
        }
        else
        {
            _items.RemoveAt(index);
            _removed.Add(itemId);
        }

        Changed();

        return left.Count > 0 ? left : null;
    }

    public void MarkDeleted(IEnumerable<int> deleted) => _removed.ExceptWith(deleted);

    public void Add(Item item)
    {
        _items.Add(item);
        Changed();
    }

    public sealed record Item(int Id, int TemplateId, int BagType, int ObjectId, int Pos, int Count, bool Bind, int RandomSkill1);
}
