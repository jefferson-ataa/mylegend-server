using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("ReloginDrop")]
public sealed class ReloginDrop
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int DropId { get; set; }

    public int Times { get; set; }

    public int ItemId { get; set; }

    public int Data { get; set; }

    public int ValidDate { get; set; }
}
