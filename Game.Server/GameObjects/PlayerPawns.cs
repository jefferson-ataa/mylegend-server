namespace Game.Server.GameObjects;

public sealed class PlayerPawns(IEnumerable<PlayerPawns.Pawn> pawns) : PlayerComponent
{
    private readonly List<Pawn> _pawns = pawns.ToList();
    private readonly HashSet<int> _stored = pawns.Select(pawn => pawn.SonType).ToHashSet();

    public IReadOnlyList<Pawn> All => _pawns;

    public IEnumerable<Pawn> InArmy => _pawns.Where(pawn => pawn.InArmy > 0);

    public int Population => _pawns.Sum(pawn => (pawn.OwnPawns + pawn.InArmy) * pawn.UnitPopulation);

    public Pawn? Find(int sonType) => _pawns.Find(pawn => pawn.SonType == sonType);

    public bool IsStored(int sonType) => _stored.Contains(sonType);

    public Pawn Recruit(int sonType, int templateId, int count, int unitPopulation)
    {
        var index = _pawns.FindIndex(pawn => pawn.SonType == sonType);
        var pawn = index < 0
            ? new Pawn(sonType, templateId, count, unitPopulation)
            : _pawns[index] with { OwnPawns = _pawns[index].OwnPawns + count };

        if (index < 0)
        {
            _pawns.Add(pawn);
        }
        else
        {
            _pawns[index] = pawn;
        }

        Changed();

        return pawn;
    }

    public IReadOnlyList<Pawn> PutInArmy(int sonType, int count)
    {
        var changed = new List<Pawn>();

        for (var index = 0; index < _pawns.Count; index++)
        {
            var pawn = _pawns[index];
            var wanted = pawn.SonType == sonType ? count : 0;

            if (pawn.InArmy == wanted)
            {
                continue;
            }

            var total = pawn.OwnPawns + pawn.InArmy;

            if (wanted > total)
            {
                throw new InvalidOperationException($"Troop {sonType} has only {total} soldiers");
            }

            _pawns[index] = pawn with { OwnPawns = total - wanted, InArmy = wanted };
            changed.Add(_pawns[index]);
        }

        if (changed.Count > 0)
        {
            Changed();
        }

        return changed;
    }

    public void MarkStored(IEnumerable<int> inserted) => _stored.UnionWith(inserted);

    public sealed record Pawn(int SonType, int TemplateId, int OwnPawns, int UnitPopulation, int InArmy = 0);
}
