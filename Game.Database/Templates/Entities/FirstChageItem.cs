using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("FirstChageItem")]
public sealed class FirstChageItem
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    [Column("job")]
    public int Job { get; set; }

    [Column("itemid")]
    public int Itemid { get; set; }

    [Column("counts")]
    public int Counts { get; set; }
}
