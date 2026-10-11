using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("QuestTempInfo")]
[Index(nameof(TemplateId), IsUnique = true)]
public sealed class QuestTempInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int TemplateId { get; set; }

    public int TemplateType { get; set; }

    [MaxLength(100)]
    public string Title { get; set; } = "";

    [MaxLength(2000)]
    public string Detail { get; set; } = "";

    [MaxLength(100)]
    public string Objective { get; set; } = "";

    public int NeedFightId { get; set; }

    public int NeedBuildingTemp { get; set; }

    public int NeedItemTemp { get; set; }

    public int NeedPos { get; set; }

    public int NeedMinLevel { get; set; }

    public int NeedMaxLevel { get; set; }

    [MaxLength(100)]
    public string PreQuestId { get; set; } = "";

    public bool IsLeague { get; set; }

    public bool IsAuto { get; set; }

    public bool IsRepeat { get; set; }

    public bool IsLost { get; set; }

    public int RepeatInterval { get; set; }

    public int RepeatMax { get; set; }

    public int RewardPlayGP { get; set; }

    public int RewardHeroGP { get; set; }

    public int RewardGold { get; set; }

    public int RewardCrystal { get; set; }

    public int RewardDower { get; set; }

    public int RewardMoney { get; set; }

    public int RewardConsortiaOffer { get; set; }

    public int RewardPlayerOffer { get; set; }

    public DateTime StartDate { get; set; }

    public DateTime EndDate { get; set; }

    [MaxLength(100)]
    public string WeekSpace { get; set; } = "";

    [MaxLength(100)]
    public string HourSpace { get; set; } = "";

    public int RewardStrategy { get; set; }

    [MaxLength(100)]
    public string Sort { get; set; } = "";

    public int ShowType { get; set; }
}
