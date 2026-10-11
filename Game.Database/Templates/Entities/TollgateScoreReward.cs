using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("TollgateScoreReward")]
public sealed class TollgateScoreReward
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int DropId { get; set; }

    [MaxLength(100)]
    public string Order { get; set; } = "";

    public int TemplateId { get; set; }

    public int Count { get; set; }
}
