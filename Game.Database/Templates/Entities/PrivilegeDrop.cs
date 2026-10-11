using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("PrivilegeDrop")]
public sealed class PrivilegeDrop
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int DropId { get; set; }

    public int ItemId { get; set; }

    public int Count { get; set; }

    [MaxLength(100)]
    public string Job { get; set; } = "";

    public int Order { get; set; }
}
