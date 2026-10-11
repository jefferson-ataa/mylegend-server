using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("TimeDropInfo")]
public sealed class TimeDropInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int DropId { get; set; }

    public int Grade { get; set; }

    public int TemplateId { get; set; }

    public int Data { get; set; }

    public int Job { get; set; }

    public int ValidDate { get; set; }
}
