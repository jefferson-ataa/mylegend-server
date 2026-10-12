using com.road.yishi.proto.army;
using Game.Database.Templates;
using Game.Database.Templates.Entities;
using Game.Server.Enums;
using Game.Server.GameObjects;
using Game.Server.Network;
using Game.Server.Packets.Dispatch;
using Microsoft.Extensions.Logging;

namespace Game.Server.Packets.Handlers;

[Packet(Opcode.HeroFastKey)]
public sealed class HeroFastKeyHandler(TemplateCatalog templates, ILogger<HeroFastKeyHandler> logger) : PlayerPacketHandler<HeroFastKeyMsg>
{
    private const int MaxLength = 64;
    private const int EmptySlot = -1;
    private const int SkillLevels = 100;

    protected override ValueTask HandleAsync(GameClient client, GamePlayer player, HeroFastKeyMsg message)
    {
        var fastKey = message.FastKey ?? "";

        if (!IsValid(player, fastKey))
        {
            logger.LogWarning("Player {PlayerId} set an invalid skill bar {FastKey}", player.PlayerId, fastKey);

            return ValueTask.CompletedTask;
        }

        player.Profile.SetFastKey(fastKey);

        return ValueTask.CompletedTask;
    }

    private bool IsValid(GamePlayer player, string fastKey)
    {
        if (fastKey.Length > MaxLength)
        {
            return false;
        }

        var skills = templates.Get<GameHeroTempInfo>(player.Profile.Pic).SkillScript
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(skill => int.TryParse(skill, out var id) ? id / SkillLevels : 0)
            .ToHashSet();

        return fastKey.Split(',', StringSplitOptions.RemoveEmptyEntries)
            .All(slot => int.TryParse(slot, out var id) && (id == EmptySlot || skills.Contains(id)));
    }
}
