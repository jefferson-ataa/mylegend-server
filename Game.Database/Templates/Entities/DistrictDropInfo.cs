using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("DistrictDropInfo")]
public sealed class DistrictDropInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int District { get; set; }

    public int ItemId { get; set; }

    public int Count { get; set; }

    public int ValidDate { get; set; }
}
