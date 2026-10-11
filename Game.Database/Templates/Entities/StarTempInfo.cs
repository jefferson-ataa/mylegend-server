using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("StarTempInfo")]
[Index(nameof(TemplateId), IsUnique = true)]
public sealed class StarTempInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int TemplateId { get; set; }

    public int MasterType { get; set; }

    public int SonType { get; set; }

    public int NeedGrades { get; set; }

    [MaxLength(100)]
    public string TemplateName { get; set; } = "";

    [MaxLength(100)]
    public string Job { get; set; } = "";

    public int Power { get; set; }

    public int Agility { get; set; }

    public int Intellect { get; set; }

    public int Captain { get; set; }

    public int Attack { get; set; }

    public int Defence { get; set; }

    public int Physique { get; set; }

    public int MagicAttack { get; set; }

    public int MagicDefence { get; set; }

    public int ForceHit { get; set; }

    public int Parry { get; set; }

    public int Live { get; set; }

    public int Conat { get; set; }

    [MaxLength(100)]
    public string Icon { get; set; } = "";

    [MaxLength(100)]
    public string Description { get; set; } = "";

    public int Profile { get; set; }

    public int SellGold { get; set; }

    public int StarPoint { get; set; }

    public int SellGp { get; set; }

    [MaxLength(100)]
    public string DefaultSkill { get; set; } = "";
}
