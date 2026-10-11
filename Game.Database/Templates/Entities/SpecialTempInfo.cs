using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("SpecialTempInfo")]
[Index(nameof(TemplateId), IsUnique = true)]
public sealed class SpecialTempInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int TemplateId { get; set; }

    [MaxLength(100)]
    public string TemplateName { get; set; } = "";

    [MaxLength(400)]
    public string Description { get; set; } = "";

    public int MasterType { get; set; }

    public int Grades { get; set; }

    public int CurProperty { get; set; }

    public int TarProperty { get; set; }

    public int ChangeRandom { get; set; }

    public int ChangeNumber { get; set; }

    public int PawnMasterType { get; set; }

    [MaxLength(100)]
    public string ResPath { get; set; } = "";

    public int TakeRandom { get; set; }
}
