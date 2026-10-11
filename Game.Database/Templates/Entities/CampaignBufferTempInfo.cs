using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("CampaignBufferTempInfo")]
[Index(nameof(TemplateId), IsUnique = true)]
public sealed class CampaignBufferTempInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int TemplateId { get; set; }

    [MaxLength(100)]
    public string TemplateName { get; set; } = "";

    [MaxLength(100)]
    public string Icon { get; set; } = "";

    public int Types { get; set; }

    public int Grades { get; set; }

    public int Attack { get; set; }

    public int Defence { get; set; }

    public int MagicAttack { get; set; }

    public int MagicDefence { get; set; }

    public int Leadpawn { get; set; }

    public int Live { get; set; }

    public int Crit { get; set; }

    public int Block { get; set; }

    [MaxLength(400)]
    public string Description { get; set; } = "";
}
