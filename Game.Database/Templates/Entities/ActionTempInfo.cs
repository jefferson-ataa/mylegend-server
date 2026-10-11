using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("ActionTempInfo")]
[Index(nameof(ActionId), IsUnique = true)]
public sealed class ActionTempInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int ActionId { get; set; }

    [MaxLength(100)]
    public string ActionName { get; set; } = "";

    public int AttackTimes { get; set; }

    public int FrameNum { get; set; }

    public int AttackType { get; set; }
}
