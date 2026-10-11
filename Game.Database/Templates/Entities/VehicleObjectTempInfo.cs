using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("VehicleObjectTempInfo")]
[Index(nameof(TemplateId), IsUnique = true)]
public sealed class VehicleObjectTempInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int TemplateId { get; set; }

    [MaxLength(100)]
    public string TemplateName { get; set; } = "";

    public int Attack { get; set; }

    public int NeedDiamond { get; set; }

    public int Defence { get; set; }

    public int Hp { get; set; }

    public int Dodge { get; set; }

    public int GeniusSkill { get; set; }

    public int NormalSkill { get; set; }

    [MaxLength(100)]
    public string Description { get; set; } = "";

    [MaxLength(100)]
    public string Avatar { get; set; } = "";

    public int NeedGrades { get; set; }

    public int Speed { get; set; }

    public int Sort { get; set; }
}
