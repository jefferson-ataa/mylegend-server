using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("MapPhysicsTempInfo")]
[Index(nameof(TemplateId), IsUnique = true)]
public sealed class MapPhysicsTempInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int TemplateId { get; set; }

    [MaxLength(100)]
    public string MapPhysicsTempName { get; set; } = "";

    public int MasterType { get; set; }

    public int SonType { get; set; }

    public int Grades { get; set; }

    public int RefreshTime { get; set; }

    public int Property1 { get; set; }

    public int Property2 { get; set; }

    public int Property3 { get; set; }

    public int Property4 { get; set; }

    public int Property5 { get; set; }

    public int Property6 { get; set; }

    [MaxLength(100)]
    public string Description { get; set; } = "";

    public int HeroGP { get; set; }
}
