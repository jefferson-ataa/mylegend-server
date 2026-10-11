using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("RewardTempInfo")]
[Index(nameof(TemplateId), IsUnique = true)]
public sealed class RewardTempInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int TemplateId { get; set; }

    [MaxLength(100)]
    public string Title { get; set; } = "";

    public int Type { get; set; }

    [MaxLength(2000)]
    public string Detail { get; set; } = "";

    public int NeedFightId { get; set; }

    public int NeedMinLevel { get; set; }

    public int NeedMaxLevel { get; set; }

    public bool IsLeague { get; set; }

    public int RewardPlayGP { get; set; }

    public int RewardGold { get; set; }

    public int RewardStrategy { get; set; }

    public int Rands { get; set; }

    public int ShowType { get; set; }

    public DateTime StartDate { get; set; }

    public DateTime EndDate { get; set; }
}
