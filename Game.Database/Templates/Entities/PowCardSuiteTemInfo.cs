using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("PowCardSuiteTemInfo")]
[Index(nameof(TemplateId), IsUnique = true)]
public sealed class PowCardSuiteTemInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int TemplateId { get; set; }

    [MaxLength(100)]
    public string TemplateName { get; set; } = "";

    public int Template1 { get; set; }

    public int Template2 { get; set; }

    public int Template3 { get; set; }

    public int Template4 { get; set; }

    public int Template5 { get; set; }

    public int Template6 { get; set; }

    public int Template7 { get; set; }

    public int Template8 { get; set; }

    public int Template1s { get; set; }

    public int Template2s { get; set; }

    public int Template3s { get; set; }

    public int Template4s { get; set; }

    public int Template5s { get; set; }

    public int Template6s { get; set; }

    public int Template7s { get; set; }

    public int Template8s { get; set; }

    public int Property1 { get; set; }

    public int Property2 { get; set; }

    public int Property3 { get; set; }

    public int Property4 { get; set; }

    public int Property5 { get; set; }

    public int Property6 { get; set; }

    public int Property7 { get; set; }

    public int Property8 { get; set; }

    [Column("fixvalue")]
    public int Fixvalue { get; set; }

    [Column("percent")]
    public int Percent { get; set; }

    [Column("camptype")]
    public int Camptype { get; set; }

    public int OrderId { get; set; }

    [MaxLength(100)]
    public string Icon { get; set; } = "";
}
