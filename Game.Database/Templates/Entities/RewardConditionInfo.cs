using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("RewardConditionInfo")]
[Index(nameof(TemplateId), IsUnique = true)]
public sealed class RewardConditionInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int TemplateId { get; set; }

    public int CondictionType { get; set; }

    [MaxLength(100)]
    public string CondictionTitle { get; set; } = "";

    public int Para1 { get; set; }

    public int Para2 { get; set; }

    public int Para3 { get; set; }

    [MaxLength(100)]
    public string Para4 { get; set; } = "";

    [MaxLength(400)]
    public string Para5 { get; set; } = "";
}
