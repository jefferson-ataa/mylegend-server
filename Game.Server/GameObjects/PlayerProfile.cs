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
    int loginState) : PlayerComponent
{
    public string NickName { get; } = nickName;

    public int Sex { get; } = sex;

    public int Pic { get; } = pic;

    public int Camp { get; } = camp;

    public int Job { get; } = job;

    public int Grades { get; } = grades;

    public int Gp { get; } = gp;

    public int Repute { get; } = repute;

    public int Point { get; } = point;

    public int GiftToken { get; } = giftToken;

    public int NoviceProcess { get; private set; } = noviceProcess;

    public byte[] QuestSite { get; } = questSite;

    public int LoginState { get; private set; } = loginState;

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

    public void SetLoginState(int loginState)
    {
        if (LoginState == loginState)
        {
            return;
        }

        LoginState = loginState;
        Changed();
    }
}
