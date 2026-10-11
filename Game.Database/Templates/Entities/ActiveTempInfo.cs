using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("ActiveTempInfo")]
[Index(nameof(TemplateId), IsUnique = true)]
public sealed class ActiveTempInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int TemplateId { get; set; }

    public int Sort { get; set; }

    [MaxLength(100)]
    public string ActiveName { get; set; } = "";

    [MaxLength(100)]
    public string ActiveTime { get; set; } = "";

    public int MaxCount { get; set; }

    public int Levels { get; set; }

    public int Gold { get; set; }

    public int Exp { get; set; }

    public int Strategy { get; set; }

    [MaxLength(2000)]
    public string Detail { get; set; } = "";

    [MaxLength(100)]
    public string DropList { get; set; } = "";

    public int Type { get; set; }
}
