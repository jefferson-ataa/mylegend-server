using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("SkillPropertyTempInfo")]
[Index(nameof(TemplateId), IsUnique = true)]
public sealed class SkillPropertyTempInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int TemplateId { get; set; }

    public bool AddType { get; set; }

    public int Power { get; set; }

    public int Agility { get; set; }

    public int Intellect { get; set; }

    public int Captain { get; set; }

    public int Physique { get; set; }

    public int Attack { get; set; }

    public int Defence { get; set; }

    public int MagicAttack { get; set; }

    public int MagicDefence { get; set; }

    public int ForceHit { get; set; }

    public int Live { get; set; }

    public int Conat { get; set; }

    public int Parry { get; set; }
}
