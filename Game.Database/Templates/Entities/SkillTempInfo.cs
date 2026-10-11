using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("SkillTempInfo")]
[Index(nameof(TemplateId), IsUnique = true)]
public sealed class SkillTempInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int TemplateId { get; set; }

    [MaxLength(400)]
    public string TemplateName { get; set; } = "";

    [MaxLength(100)]
    public string Icons { get; set; } = "";

    public int MasterType { get; set; }

    public int SonType { get; set; }

    public int Grades { get; set; }

    [MaxLength(100)]
    public string PreTemplateId { get; set; } = "";

    public int NextTemplateId { get; set; }

    public int NeedPlayerGrade { get; set; }

    public int Index { get; set; }

    public int UseWay { get; set; }

    public int AppearTime { get; set; }

    public int AcceptObject { get; set; }

    public int ActionId { get; set; }

    public int Cost { get; set; }

    public int QTETime { get; set; }

    public int Parameter1 { get; set; }

    public int Parameter2 { get; set; }

    public int Parameter3 { get; set; }

    public int Priority { get; set; }

    [MaxLength(400)]
    public string BufferIds { get; set; } = "";

    public int ProperType { get; set; }

    public int CountWay { get; set; }

    public int CoolDown { get; set; }

    [MaxLength(2000)]
    public string Description { get; set; } = "";

    public int IsUseOnDead { get; set; }

    public int AppearCD { get; set; }

    [MaxLength(100)]
    public string OwnRequirements { get; set; } = "";
}
