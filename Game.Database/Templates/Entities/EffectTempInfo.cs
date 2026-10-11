using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("EffectTempInfo")]
[Index(nameof(TemplateId), IsUnique = true)]
public sealed class EffectTempInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int TemplateId { get; set; }

    public int Camp { get; set; }

    [MaxLength(100)]
    public string EffectName { get; set; } = "";

    public int OwnTypes { get; set; }

    public int MaxGrade { get; set; }

    public int PlayerGrade { get; set; }

    public int PreBuildingtemplateId { get; set; }

    public int PreTemplateId { get; set; }

    public int UseType { get; set; }

    public int PropertyType1 { get; set; }

    public int Property1 { get; set; }

    public int PropertyType2 { get; set; }

    public int Property2 { get; set; }

    public int PropertyType3 { get; set; }

    public int Property3 { get; set; }

    [MaxLength(400)]
    public string Description { get; set; } = "";

    [MaxLength(100)]
    public string Icon { get; set; } = "";
}
