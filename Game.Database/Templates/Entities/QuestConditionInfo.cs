using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("QuestConditionInfo")]
public sealed class QuestConditionInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int TemplateId { get; set; }

    public int CondictionType { get; set; }

    [MaxLength(100)]
    public string CondictionTitle { get; set; } = "";

    [MaxLength(100)]
    public string Para1 { get; set; } = "";

    public int Para2 { get; set; }

    public int Para3 { get; set; }

    [MaxLength(100)]
    public string Para4 { get; set; } = "";
}
