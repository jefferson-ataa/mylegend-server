using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("DropViewInfo")]
public sealed class DropViewInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int CondictionType { get; set; }

    public int Site { get; set; }

    [MaxLength(100)]
    public string Names { get; set; } = "";

    [MaxLength(100)]
    public string Res { get; set; } = "";
}
