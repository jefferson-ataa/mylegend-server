using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("ConsortiaLevelInfo")]
[Index(nameof(TemplateId), IsUnique = true)]
public sealed class ConsortiaLevelInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int TemplateId { get; set; }

    public int Types { get; set; }

    public int Levels { get; set; }

    [MaxLength(100)]
    public string LevelName { get; set; } = "";

    public int PreTemplateId { get; set; }

    [MaxLength(100)]
    public string NextTemplateId { get; set; } = "";

    public int NeedOffer { get; set; }

    public int CodeTime { get; set; }

    public int Property1 { get; set; }

    public int Property2 { get; set; }

    public int Property3 { get; set; }

    [MaxLength(100)]
    public string Icon { get; set; } = "";

    [MaxLength(400)]
    public string Description { get; set; } = "";
}
