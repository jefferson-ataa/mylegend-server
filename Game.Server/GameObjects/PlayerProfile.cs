using Game.Database.Templates;
using Game.Database.Templates.Entities;
using Game.Server.Enums;

namespace Game.Server.GameObjects;

public sealed class PlayerProfile(
    string nickName,
    int sex,
    int pic,
    int camp,
    int job,
    int grades,
    int gp,
    int repute,
    int point,
    int giftToken,
    int noviceProcess,
    byte[] questSite,
    int loginState,
    string fastKey = "",
    int gradeProcess = 0,
    int weary = 0,
    DateTime wearyRechargedAt = default,
    int wearyLimit = 0,
    DateTime taxedAt = default,
    int alchemyCount = 0,
    DateTime alchemyAt = default,
    int leedProcess = 0,
    DateTime leedProcessAt = default,
    long strategy = 0,
    int refiningSoulCount = 0,
    DateTime refiningSoulAt = default) : PlayerComponent
{
    public string NickName { get; } = nickName;

    public int Sex { get; } = sex;

    public int Pic { get; } = pic;

    public int Camp { get; } = camp;

    public int Job { get; } = job;

    public int Grades { get; private set; } = grades;

    public int Gp { get; private set; } = gp;

    public int Repute { get; } = repute;

    public int Point { get; private set; } = point;

    public int GiftToken { get; private set; } = giftToken;

    public int GradeProcess { get; private set; } = gradeProcess;

    public int Weary { get; private set; } = weary;

    public DateTime WearyRechargedAt { get; private set; } = wearyRechargedAt;

    public int WearyLimit { get; private set; } = wearyLimit;

    public DateTime TaxedAt { get; private set; } = taxedAt;

    public int AlchemyCount { get; private set; } = alchemyCount;

    public DateTime AlchemyAt { get; private set; } = alchemyAt;

    public int LeedProcess { get; private set; } = leedProcess;

    public DateTime LeedProcessAt { get; private set; } = leedProcessAt;

    public long Strategy { get; private set; } = strategy;

    public int RefiningSoulCount { get; private set; } = refiningSoulCount;

    public DateTime RefiningSoulAt { get; private set; } = refiningSoulAt;

    public int NoviceProcess { get; private set; } = noviceProcess;

    public byte[] QuestSite { get; } = questSite;

    public int LoginState { get; private set; } = loginState;

    public string FastKey { get; private set; } = fastKey;

    public int RechargeWeary(DateTime localNow, int hour, int amount, int max)
    {
        if (WearyRechargedAt == default)
        {
            WearyRechargedAt = localNow;
            Changed();

            return 0;
        }

        var recharges = (int)(LastRecharge(localNow, hour) - LastRecharge(WearyRechargedAt, hour)).TotalDays;

        if (recharges <= 0)
        {
            return 0;
        }

        var before = Weary;
        Weary = Math.Max(Weary, (int)Math.Min(max, Weary + (long)recharges * amount));
        WearyRechargedAt = localNow;
        WearyLimit = 0;
        Changed();

        return Weary - before;
    }

    public int DrinkWeary(int amount, int max, int dailyLimit)
    {
        var gained = Math.Max(0, Math.Min(amount, Math.Min(max - Weary, dailyLimit - WearyLimit)));

        if (gained > 0)
        {
            Weary += gained;
            WearyLimit += gained;
            Changed();
        }

        return gained;
    }

    public bool SpendWeary(int amount)
    {
        if (amount > Weary)
        {
            return false;
        }

        Weary -= amount;
        Changed();

        return true;
    }

    public bool TaxesResetSince(DateTime localNow, int hour) =>
        TaxedAt == default || LastRecharge(localNow, hour) > LastRecharge(TaxedAt, hour);

    public int AlchemiesToday(DateTime localNow, int hour) => CountToday(AlchemyAt, AlchemyCount, localNow, hour);

    public int RefiningsToday(DateTime localNow, int hour) => CountToday(RefiningSoulAt, RefiningSoulCount, localNow, hour);

    public void RefineSoul(DateTime localNow, int hour, int soul)
    {
        RefiningSoulCount = RefiningsToday(localNow, hour) + 1;
        RefiningSoulAt = localNow;
        Strategy += soul;
        Changed();
    }

    public void EarnStrategy(long amount)
    {
        Strategy += amount;
        Changed();
    }

    public void Transmute(DateTime localNow, int hour)
    {
        AlchemyCount = AlchemiesToday(localNow, hour) + 1;
        AlchemyAt = localNow;
        Changed();
    }

    public int BoxesOpened(DateTime dayStart) => LeedProcessAt >= dayStart ? LeedProcess : 0;

    public void OpenBox(int site, DateTime localNow, DateTime dayStart)
    {
        LeedProcess = BoxesOpened(dayStart) | 1 << site;
        LeedProcessAt = localNow;
        Changed();
    }

    public void Tax(DateTime localNow)
    {
        TaxedAt = localNow;
        Changed();
    }

    public bool SpendDiamonds(int cost, bool boundFirst)
    {
        var bound = boundFirst ? Math.Min(GiftToken, cost) : 0;

        if (cost - bound > Point)
        {
            return false;
        }

        GiftToken -= bound;
        Point -= cost - bound;
        Changed();

        return true;
    }

    public void EarnGiftToken(int amount)
    {
        GiftToken = (int)Math.Min((long)GiftToken + amount, int.MaxValue);
        Changed();
    }

    public void OpenGradePack(int grade)
    {
        GradeProcess |= 1 << grade;
        Changed();
    }

    public int GainExperience(TemplateCatalog templates, int experience, bool discardAtMaxLevel)
    {
        if (experience <= 0)
        {
            return 0;
        }

        var table = LevelTable(templates);
        var grades = Grades;
        var gp = (long)Gp + experience;

        while (table.TryGetValue(grades + 1, out var needed) && gp >= needed)
        {
            gp -= needed;
            grades++;
        }

        if (discardAtMaxLevel && !table.ContainsKey(grades + 1))
        {
            gp = 0;
        }

        var gained = grades - Grades;
        var newGp = (int)Math.Min(gp, int.MaxValue);

        if (gained == 0 && newGp == Gp)
        {
            return 0;
        }

        Grades = grades;
        Gp = newGp;
        Changed();

        return gained;
    }

    public long TotalGp(TemplateCatalog templates) =>
        LevelTable(templates).Where(level => level.Key <= Grades).Sum(level => (long)level.Value) + Gp;

    public void FinishQuest(int questId)
    {
        var bit = questId - 1;

        if (bit < 0 || bit / 8 >= QuestSite.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(questId), questId, "The quest does not fit in the quest bitmap");
        }

        if (HasFinishedQuest(questId))
        {
            return;
        }

        QuestSite[bit / 8] |= (byte)(1 << (bit % 8));
        Changed();
    }

    public bool HasFinishedQuest(int questId)
    {
        var bit = questId - 1;

        return bit >= 0 && bit / 8 < QuestSite.Length && (QuestSite[bit / 8] & (1 << (bit % 8))) != 0;
    }

    public void SetNoviceProcess(int noviceProcess)
    {
        if (NoviceProcess == noviceProcess)
        {
            return;
        }

        NoviceProcess = noviceProcess;
        Changed();
    }

    public void SetFastKey(string fastKey)
    {
        if (FastKey == fastKey)
        {
            return;
        }

        FastKey = fastKey;
        Changed();
    }

    public void SetLoginState(int loginState)
    {
        if (LoginState == loginState)
        {
            return;
        }

        LoginState = loginState;
        Changed();
    }

    private static Dictionary<int, int> LevelTable(TemplateCatalog templates) =>
        templates.All<UpGradeTempInfo>()
            .Where(level => level.Types == (int)UpgradeType.PlayerGrade)
            .ToDictionary(level => level.Grades, level => level.Data);

    private static int CountToday(DateTime at, int count, DateTime localNow, int hour) =>
        at == default || LastRecharge(localNow, hour) > LastRecharge(at, hour) ? 0 : count;

    private static DateTime LastRecharge(DateTime at, int hour)
    {
        var today = at.Date.AddHours(hour);

        return at >= today ? today : today.AddDays(-1);
    }
}
