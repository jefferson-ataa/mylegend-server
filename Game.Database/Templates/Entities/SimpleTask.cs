using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("SimpleTask")]
[Index(nameof(TaskId), IsUnique = true)]
public sealed class SimpleTask
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int TaskId { get; set; }

    public int Type { get; set; }

    [MaxLength(400)]
    public string Detail { get; set; } = "";

    public int IParam1 { get; set; }

    public int IParam2 { get; set; }

    public int IParam3 { get; set; }

    public int IParam4 { get; set; }

    public int IParam5 { get; set; }

    public int SParam1 { get; set; }
}
