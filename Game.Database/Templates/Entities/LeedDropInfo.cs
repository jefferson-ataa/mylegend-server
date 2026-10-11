using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("LeedDropInfo")]
public sealed class LeedDropInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    [Column("site")]
    public int Site { get; set; }

    [Column("itemId")]
    public int ItemId { get; set; }

    [Column("count")]
    public int Count { get; set; }

    public int ValidDate { get; set; }
}
