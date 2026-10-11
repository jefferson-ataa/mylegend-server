using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("UpGradeTempInfo")]
[Index(nameof(Id), IsUnique = true)]
public sealed class UpGradeTempInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int Id { get; set; }

    public int Types { get; set; }

    public int TemplateId { get; set; }

    [MaxLength(100)]
    public string TemplateName { get; set; } = "";

    public int Grades { get; set; }

    public int Data { get; set; }

    public int ActiveObject { get; set; }
}
