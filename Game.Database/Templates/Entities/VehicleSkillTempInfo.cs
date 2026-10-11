using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("VehicleSkillTempInfo")]
[Index(nameof(TemplateId), IsUnique = true)]
public sealed class VehicleSkillTempInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int TemplateId { get; set; }

    public int ActionId { get; set; }

    [MaxLength(100)]
    public string TemplateName { get; set; } = "";

    [MaxLength(100)]
    public string Icons { get; set; } = "";

    public int CastTime { get; set; }

    public int CoolDown { get; set; }

    public int InjuryEffect { get; set; }

    public int IFF { get; set; }

    public int Power { get; set; }

    public int Power2 { get; set; }

    public int Maximum { get; set; }

    public int AttackRange { get; set; }

    public int DamageCoverage { get; set; }

    [MaxLength(400)]
    public string Description { get; set; } = "";

    [MaxLength(100)]
    public string? Buffs { get; set; }
}
