using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("PetChallengeReward")]
public sealed class PetChallengeReward
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int Type { get; set; }

    [MaxLength(100)]
    public string Ranking { get; set; } = "";

    public int RewardType { get; set; }

    public int TemplateId { get; set; }

    public int Count { get; set; }
}
