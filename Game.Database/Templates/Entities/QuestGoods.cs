using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("QuestGoods")]
public sealed class QuestGoods
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int TemplateId { get; set; }

    public int RewardItemID { get; set; }

    public bool IsSelect { get; set; }

    public int RewardItemCount { get; set; }

    public int ToJob { get; set; }

    public int ValidDate { get; set; }
}
