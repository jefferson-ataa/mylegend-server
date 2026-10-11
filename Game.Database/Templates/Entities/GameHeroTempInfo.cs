using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("GameHeroTempInfo")]
[Index(nameof(TemplateId), IsUnique = true)]
public sealed class GameHeroTempInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int TemplateId { get; set; }

    [MaxLength(100)]
    public string TemplateName { get; set; } = "";

    public int HeroType { get; set; }

    public int Job { get; set; }

    public int Sexs { get; set; }

    [MaxLength(100)]
    public string Icon { get; set; } = "";

    public int Grades { get; set; }

    public int AI { get; set; }

    public int DefaultSkill { get; set; }

    public int Power { get; set; }

    public int Agility { get; set; }

    public int Intellect { get; set; }

    public int Captain { get; set; }

    public int Physique { get; set; }

    public int Attack { get; set; }

    public int Defence { get; set; }

    public int MagicAttack { get; set; }

    public int MagicDefence { get; set; }

    public int Live { get; set; }

    public int Conat { get; set; }

    public int ForceHit { get; set; }

    public int Parry { get; set; }

    [MaxLength(100)]
    public string SkillScript { get; set; } = "";

    [MaxLength(100)]
    public string ResPath { get; set; } = "";

    [MaxLength(100)]
    public string ArmPath { get; set; } = "";

    [MaxLength(100)]
    public string ClothPath { get; set; } = "";

    [MaxLength(100)]
    public string RejectType { get; set; } = "";

    [MaxLength(100)]
    public string AddName { get; set; } = "";

    public int FireResi { get; set; }

    public int WaterResi { get; set; }

    public int ElectResi { get; set; }

    public int WindResi { get; set; }

    public int DarkResi { get; set; }

    public int LightResi { get; set; }
}
