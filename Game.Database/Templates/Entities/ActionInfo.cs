using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("ActionInfo")]
public sealed class ActionInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int ActionId { get; set; }

    public int ActionType { get; set; }

    public int Frame { get; set; }

    [MaxLength(400)]
    public string Para { get; set; } = "";

    public int Sex { get; set; }
}
