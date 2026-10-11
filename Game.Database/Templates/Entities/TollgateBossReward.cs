using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("TollgateBossReward")]
public sealed class TollgateBossReward
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int DropId { get; set; }

    public int ItemId { get; set; }

    public int Floor { get; set; }

    public int Type { get; set; }

    public int Count { get; set; }
}
