using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("GuideValueTemp")]
[Index(nameof(Id), IsUnique = true)]
public sealed class GuideValueTemp
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int Id { get; set; }

    public int Type { get; set; }

    public int MinLv { get; set; }

    public int MaxLv { get; set; }

    public int Parameter1 { get; set; }

    public int Parameter2 { get; set; }

    public int Parameter3 { get; set; }

    public int Parameter4 { get; set; }

    public int Parameter5 { get; set; }
}
