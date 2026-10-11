using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("LeedTempInfo")]
[Index(nameof(TemplateId), IsUnique = true)]
public sealed class LeedTempInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int TemplateId { get; set; }

    [MaxLength(100)]
    public string Title { get; set; } = "";

    public int PassCount { get; set; }

    public int Num { get; set; }

    public int Sort { get; set; }
}
