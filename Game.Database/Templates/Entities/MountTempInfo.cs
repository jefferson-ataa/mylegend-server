using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("MountTempInfo")]
[Index(nameof(TemplateId), IsUnique = true)]
public sealed class MountTempInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int TemplateId { get; set; }

    [MaxLength(100)]
    public string TemplateName { get; set; } = "";

    public int MountType { get; set; }

    public int Power { get; set; }

    public int Intellect { get; set; }

    public int Physique { get; set; }

    public int Agility { get; set; }

    public int ExpandLevel { get; set; }

    public int Speed { get; set; }

    [MaxLength(100)]
    public string AvatarPath { get; set; } = "";

    public int NeedItemId { get; set; }

    public int Property1 { get; set; }

    public int Property2 { get; set; }

    public int NeedMountGrade { get; set; }

    [MaxLength(400)]
    public string Description { get; set; } = "";

    public int SoulScore { get; set; }

    public int Sort { get; set; }

    public int IsFly { get; set; }

    public int IsStand { get; set; }
}
