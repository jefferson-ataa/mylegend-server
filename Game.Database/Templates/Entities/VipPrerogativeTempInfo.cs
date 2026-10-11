using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("VipPrerogativeTempInfo")]
[Index(nameof(Id), IsUnique = true)]
public sealed class VipPrerogativeTempInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    [Column("id")]
    public int Id { get; set; }

    [Column("name")]
    [MaxLength(100)]
    public string Name { get; set; } = "";

    [Column("type")]
    public int Type { get; set; }

    [Column("grade")]
    public int Grade { get; set; }

    [Column("para1")]
    public int Para1 { get; set; }

    [Column("para2")]
    public int Para2 { get; set; }

    [Column("para3")]
    [MaxLength(100)]
    public string Para3 { get; set; } = "";
}
