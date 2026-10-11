using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("SkillBufferTempInfo")]
[Index(nameof(Id), IsUnique = true)]
public sealed class SkillBufferTempInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int Id { get; set; }

    [MaxLength(400)]
    public string BufferName { get; set; } = "";

    public int AttackData { get; set; }

    public int AddWay { get; set; }

    public int AttackType { get; set; }

    public int AttackObject { get; set; }

    public int ValidCount { get; set; }

    public int AttackWay { get; set; }

    public int AttackValue { get; set; }

    public int CountWay { get; set; }

    [MaxLength(100)]
    public string Icon { get; set; } = "";

    [MaxLength(100)]
    public string AddEffect { get; set; } = "";

    [MaxLength(100)]
    public string ActionEffect { get; set; } = "";

    public int ValuePercent { get; set; }

    [MaxLength(100)]
    public string LastEffect { get; set; } = "";

    public int PressCount { get; set; }

    [MaxLength(100)]
    public string TalentEffIds { get; set; } = "";
}
