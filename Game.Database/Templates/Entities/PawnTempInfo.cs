using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("PawnTempInfo")]
[Index(nameof(TemplateId), IsUnique = true)]
public sealed class PawnTempInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int TemplateId { get; set; }

    public int MasterType { get; set; }

    public int SonType { get; set; }

    public int Camp { get; set; }

    public int Level { get; set; }

    public int NextLevelTemplateId { get; set; }

    [MaxLength(100)]
    public string PawnName { get; set; } = "";

    [MaxLength(400)]
    public string Description { get; set; } = "";

    public int CrystalsConsume { get; set; }

    public int GoldConsume { get; set; }

    public int NeedBuilding { get; set; }

    public int NeedTime { get; set; }

    public int NeedPopulation { get; set; }

    public int Live { get; set; }

    public int Attack { get; set; }

    public int Defence { get; set; }

    public int MagicAttack { get; set; }

    public int MagicDefence { get; set; }

    public int ForceHit { get; set; }

    public int Parry { get; set; }

    [MaxLength(100)]
    public string Swf { get; set; } = "";

    public int AttackType { get; set; }

    public int DefaultSkill { get; set; }

    [MaxLength(100)]
    public string Icon { get; set; } = "";

    [MaxLength(100)]
    public string HighSkill { get; set; } = "";

    [MaxLength(100)]
    public string HeroSkill { get; set; } = "";

    public int AI { get; set; }

    public int FireResi { get; set; }

    public int WaterResi { get; set; }

    public int ElectResi { get; set; }

    public int WindResi { get; set; }

    public int DarkResi { get; set; }

    public int LightResi { get; set; }
}
