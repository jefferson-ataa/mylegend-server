using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("CampaignDataInfo")]
[Index(nameof(Id), IsUnique = true)]
public sealed class CampaignDataInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int Id { get; set; }

    public int CampaignId { get; set; }

    [MaxLength(100)]
    public string NodeName { get; set; } = "";

    public int MasterType { get; set; }

    public int SonType { get; set; }

    public int Property1 { get; set; }

    public int Property2 { get; set; }

    public int Property3 { get; set; }

    public int Property4 { get; set; }

    public int HeroGP { get; set; }

    public int Level { get; set; }

    public int BattleType { get; set; }

    public int StyleType { get; set; }

    public int Formation { get; set; }

    [MaxLength(100)]
    public string PatrolPos { get; set; } = "";

    public int AttackTypes { get; set; }

    public int NameColor { get; set; }

    public int SizeType { get; set; }

    public int Param1 { get; set; }

    public int Param2 { get; set; }

    public int Param3 { get; set; }

    [MaxLength(100)]
    public string Param4 { get; set; } = "";

    public int Param5 { get; set; }

    [MaxLength(100)]
    public string Param6 { get; set; } = "";

    [MaxLength(100)]
    public string HeroIds { get; set; } = "";
}
