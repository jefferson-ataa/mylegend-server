using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("ConfigInfo")]
public sealed class ConfigInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    [MaxLength(100)]
    public string ConfigName { get; set; } = "";

    [MaxLength(2000)]
    public string ConfigValue { get; set; } = "";

    [MaxLength(100)]
    public string Description { get; set; } = "";
}
