using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("RewardGoods")]
public sealed class RewardGoods
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int TemplateId { get; set; }

    public int RewardItemID { get; set; }

    public int RepeatMaxLevel { get; set; }

    public int RepeatMinLevel { get; set; }

    public int RepeatStep { get; set; }

    public int RewardItemCount { get; set; }
}
