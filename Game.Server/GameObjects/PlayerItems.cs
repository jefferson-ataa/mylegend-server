namespace Game.Server.GameObjects;

public sealed class PlayerItems(IEnumerable<PlayerItems.Item> items) : PlayerComponent
{
    private readonly List<Item> _items = items.ToList();

    public IReadOnlyList<Item> All => _items;

    public sealed record Item(int Id, int TemplateId, int BagType, int ObjectId, int Pos, int Count, bool Bind, int RandomSkill1);
}
