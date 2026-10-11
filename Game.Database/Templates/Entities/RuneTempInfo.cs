using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("RuneTempInfo")]
[Index(nameof(TemplateId), IsUnique = true)]
public sealed class RuneTempInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int TemplateId { get; set; }

    [MaxLength(100)]
    public string TemplateName { get; set; } = "";

    public int RuneType { get; set; }

    public int SonType { get; set; }

    [MaxLength(100)]
    public string Job { get; set; } = "";

    public int RuneGrade { get; set; }

    public int SkillTemplateId { get; set; }

    public int RuneIndex { get; set; }

    [MaxLength(100)]
    public string Icon { get; set; } = "";

    public int NextRuneId { get; set; }

    public int NeedGp { get; set; }

    public int UseCount { get; set; }

    public int NeedGrade { get; set; }

    [MaxLength(2000)]
    public string Description { get; set; } = "";
}
