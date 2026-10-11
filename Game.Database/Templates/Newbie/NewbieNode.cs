using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Newbie;

[Table("NewbieNode")]
[Index(nameof(NodeId), IsUnique = true)]
public sealed class NewbieNode
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int NodeId { get; set; }

    [MaxLength(100)]
    public string ActionType { get; set; } = "";

    [MaxLength(100)]
    public string ActionParams { get; set; } = "";

    [MaxLength(100)]
    public string Conditions { get; set; } = "";

    [MaxLength(100)]
    public string ConditionParams { get; set; } = "";

    [MaxLength(100)]
    public string ConditionInverted { get; set; } = "";

    [MaxLength(100)]
    public string ConditionSymbol { get; set; } = "";

    [MaxLength(100)]
    public string SkipConditions { get; set; } = "";

    [MaxLength(100)]
    public string SkipConditionParams { get; set; } = "";

    [MaxLength(100)]
    public string SkipConditionInverted { get; set; } = "";

    [MaxLength(100)]
    public string SkipConditionSymbol { get; set; } = "";

    [MaxLength(100)]
    public string BackConditions { get; set; } = "";

    [MaxLength(100)]
    public string BackConditionParams { get; set; } = "";

    [MaxLength(100)]
    public string BackConditionInverted { get; set; } = "";

    [MaxLength(100)]
    public string BackConditionSymbol { get; set; } = "";

    [MaxLength(100)]
    public string BackId { get; set; } = "";

    [MaxLength(100)]
    public string DelayTime { get; set; } = "";

    [MaxLength(100)]
    public string NeedWaitForComplete { get; set; } = "";

    [MaxLength(100)]
    public string SaveId { get; set; } = "";

    [MaxLength(100)]
    public string NextId { get; set; } = "";

    [MaxLength(100)]
    public string Desc { get; set; } = "";

    [MaxLength(400)]
    public string? Comment { get; set; }
}
