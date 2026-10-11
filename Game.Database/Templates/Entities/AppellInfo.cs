using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("AppellInfo")]
[Index(nameof(TemplateId), IsUnique = true)]
public sealed class AppellInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int TemplateId { get; set; }

    public int Type { get; set; }

    [MaxLength(100)]
    public string Title { get; set; } = "";

    [MaxLength(2000)]
    public string Descript { get; set; } = "";

    public int Quality { get; set; }

    public bool Notice { get; set; }

    [MaxLength(100)]
    public string Perfix { get; set; } = "";

    public int Sort { get; set; }

    public bool IsLong { get; set; }

    public int CondtionType { get; set; }

    [MaxLength(100)]
    public string Para { get; set; } = "";

    public int Job { get; set; }

    [MaxLength(100)]
    public string ShowParam { get; set; } = "";

    [MaxLength(100)]
    public string Skills { get; set; } = "";

    [MaxLength(100)]
    public string Buffs { get; set; } = "";

    public int Time { get; set; }

    public int IsHide { get; set; }
}
