using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("TalentEffectTempInfo")]
[Index(nameof(TemplateId), IsUnique = true)]
public sealed class TalentEffectTempInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int TemplateId { get; set; }

    public int EffSkillType { get; set; }

    public int EffSpPercent { get; set; }

    public int EffSpValue { get; set; }

    public int EffDamPercent { get; set; }

    public int EffDamValue { get; set; }

    public int EffCdPercent { get; set; }

    public int EffCdValue { get; set; }

    public int EffCtPercent { get; set; }

    public int EffCtValue { get; set; }

    public int EffCriValue { get; set; }

    public int EffAttackObject { get; set; }

    public int EffBuffer { get; set; }

    [MaxLength(100)]
    public string EffBufferIds { get; set; } = "";

    public int EffBufferType { get; set; }

    public int EffBuffPercent { get; set; }

    public int EffBuffValue { get; set; }

    public int EffRandPercent { get; set; }

    public int EffRandValue { get; set; }

    public int EffCountPercent { get; set; }

    public int EffCountValue { get; set; }

    public int EffIsActive { get; set; }
}
