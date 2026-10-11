using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("CampaignInfo")]
[Index(nameof(CampaignId), IsUnique = true)]
public sealed class CampaignInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int CampaignId { get; set; }

    [MaxLength(100)]
    public string CampaignName { get; set; } = "";

    public int Types { get; set; }

    public int SonTypes { get; set; }

    public int LandId { get; set; }

    public int DungeonId { get; set; }

    public int AreaId { get; set; }

    public int MinLevel { get; set; }

    public int MaxLevel { get; set; }

    public int PreCampaignId { get; set; }

    public int NextCampaignId { get; set; }

    public int Capacity { get; set; }

    public int DifficultyGrade { get; set; }

    [MaxLength(400)]
    public string Description { get; set; } = "";

    public int CardPayment { get; set; }

    public int PosX { get; set; }

    public int PosY { get; set; }

    [MaxLength(400)]
    public string Item { get; set; } = "";

    public int StandSecond { get; set; }

    public int StandardDamage { get; set; }

    public int StandardHurt { get; set; }

    public int BaseGp { get; set; }

    [MaxLength(100)]
    public string OpenTime { get; set; } = "";

    [MaxLength(100)]
    public string StopTime { get; set; } = "";
}
