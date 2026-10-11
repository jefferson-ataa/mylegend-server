using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("MapInfo")]
[Index(nameof(Id), IsUnique = true)]
public sealed class MapInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int Id { get; set; }

    public int CampaignId { get; set; }

    [MaxLength(100)]
    public string MapName { get; set; } = "";

    public int Type { get; set; }

    public int MinLevel { get; set; }

    public int MaxLevel { get; set; }

    public int Width { get; set; }

    public int Height { get; set; }

    public int MapFileId { get; set; }

    public int BattleGround { get; set; }

    [MaxLength(100)]
    public string MusicPath { get; set; } = "";

    [MaxLength(100)]
    public string Description { get; set; } = "";

    public int Index { get; set; }
}
