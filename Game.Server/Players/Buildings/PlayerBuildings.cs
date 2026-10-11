using Game.Server.Players.Storage;

namespace Game.Server.Players.Buildings;

public sealed class PlayerBuildings(IEnumerable<PlayerBuildings.Building> buildings) : PlayerComponent
{
    private readonly List<Building> _buildings = buildings.ToList();

    public IReadOnlyList<Building> All => _buildings;

    public Building? Find(int buildingId) => _buildings.Find(building => building.Id == buildingId);

    public bool Has(int sonType, int minimumGrade = 1) =>
        _buildings.Exists(building => building.SonType == sonType && building.Grade >= minimumGrade);

    public void Replace(Building building)
    {
        var index = _buildings.FindIndex(existing => existing.Id == building.Id);

        if (index < 0)
        {
            throw new InvalidOperationException($"Building {building.Id} does not belong to this castle");
        }

        if (_buildings[index] == building)
        {
            return;
        }

        _buildings[index] = building;
        Changed();
    }

    public sealed record Building(int Id, int TemplateId, int Property1, int Property2)
    {
        public int SonType => TemplateId / 100;

        public int Grade => TemplateId % 100;
    }
}
