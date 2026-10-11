using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("ServenLeadReward")]
public sealed class ServenLeadReward
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int Day { get; set; }

    public int RewardType { get; set; }

    public int TemplateId { get; set; }

    public int Count { get; set; }
}
