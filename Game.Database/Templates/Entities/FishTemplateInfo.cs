using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("FishTemplateInfo")]
[Index(nameof(TemplateId), IsUnique = true)]
public sealed class FishTemplateInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int TemplateId { get; set; }

    [MaxLength(100)]
    public string TemplateName { get; set; } = "";

    public int Type { get; set; }

    public int ChannelIds { get; set; }

    public int Level { get; set; }

    public int GP { get; set; }

    public int Score { get; set; }

    public int Speed { get; set; }

    public int Length { get; set; }

    public int IsBlock { get; set; }

    [MaxLength(100)]
    public string Path { get; set; } = "";

    public int RewardId { get; set; }

    public int RewardCount { get; set; }

    public int RageId1 { get; set; }

    public int RageCount1 { get; set; }

    public int RageId2 { get; set; }

    public int RageCount2 { get; set; }
}
