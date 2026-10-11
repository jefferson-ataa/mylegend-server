using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("VehicleBuffTempInfo")]
[Index(nameof(TemplateId), IsUnique = true)]
public sealed class VehicleBuffTempInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int TemplateId { get; set; }

    [MaxLength(100)]
    public string Name { get; set; } = "";

    [MaxLength(100)]
    public string Icon { get; set; } = "";

    public int EffectType { get; set; }

    public int EffectValue { get; set; }

    public int EffectPercent { get; set; }

    public int TogglePercent { get; set; }

    public int PrepareTime { get; set; }

    public int Duration { get; set; }

    public int Interval { get; set; }

    [MaxLength(100)]
    public string LastEffect { get; set; } = "";

    [MaxLength(400)]
    public string Description { get; set; } = "";
}
