using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("BuildingTempInfo")]
[Index(nameof(TemplateId), IsUnique = true)]
public sealed class BuildingTempInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int TemplateId { get; set; }

    public int Camp { get; set; }

    [MaxLength(100)]
    public string BuildingName { get; set; } = "";

    public int MasterType { get; set; }

    public int SonType { get; set; }

    public int BuildingGrade { get; set; }

    [MaxLength(100)]
    public string PreTemplateId { get; set; } = "";

    public int NextGradeTemplateId { get; set; }

    public int NextTemplateId { get; set; }

    public int PlayerGrades { get; set; }

    public int CrystalsConsume { get; set; }

    public int GoldConsume { get; set; }

    public int Reputation { get; set; }

    public int UpgradeTime { get; set; }

    public int Property1 { get; set; }

    public int Property2 { get; set; }

    public int Property3 { get; set; }

    public int Property4 { get; set; }

    public int Property5 { get; set; }

    public int Property6 { get; set; }

    [MaxLength(100)]
    public string Description { get; set; } = "";

    [MaxLength(100)]
    public string Activity { get; set; } = "";

    [MaxLength(100)]
    public string Icon { get; set; } = "";

    public int PosX { get; set; }

    public int PosY { get; set; }

    public int TitleX { get; set; }

    public int TitleY { get; set; }

    [MaxLength(400)]
    public string PicPath { get; set; } = "";
}
