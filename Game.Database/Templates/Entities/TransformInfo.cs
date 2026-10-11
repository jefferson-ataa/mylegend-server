using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("TransformInfo")]
[Index(nameof(TransformId), IsUnique = true)]
public sealed class TransformInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int TransformId { get; set; }

    public int Material1 { get; set; }

    public int Material2 { get; set; }

    public int Material3 { get; set; }

    public int Material4 { get; set; }

    public int Material5 { get; set; }

    public int Material6 { get; set; }

    public int Material7 { get; set; }

    public int Material8 { get; set; }

    public int CostGold { get; set; }
}
