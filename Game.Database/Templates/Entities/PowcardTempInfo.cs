using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("PowcardTempInfo")]
[Index(nameof(TemplateId), IsUnique = true)]
public sealed class PowcardTempInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int TemplateId { get; set; }

    public int MasterType { get; set; }

    public int SonType { get; set; }

    [MaxLength(100)]
    public string TemplateName { get; set; } = "";

    public int Profile { get; set; }

    [MaxLength(100)]
    public string Icon { get; set; } = "";

    [MaxLength(400)]
    public string Description1 { get; set; } = "";

    [MaxLength(400)]
    public string Description2 { get; set; } = "";

    [MaxLength(100)]
    public string Description3 { get; set; } = "";

    public int SuiteId { get; set; }

    public int BufId { get; set; }

    [Column("add")]
    public int Add { get; set; }

    [Column("fixvalue")]
    public int Fixvalue { get; set; }

    [Column("percent")]
    public int Percent { get; set; }

    [Column("para1")]
    public int Para1 { get; set; }

    public int Pos { get; set; }
}
