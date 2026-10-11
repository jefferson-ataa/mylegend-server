using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("RecoverInfo")]
[Index(nameof(Templateid), IsUnique = true)]
public sealed class RecoverInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int Templateid { get; set; }

    [MaxLength(100)]
    public string Title { get; set; } = "";

    public int MasterType { get; set; }

    public int SonType { get; set; }

    public int OneDayMax { get; set; }

    public int Max { get; set; }

    public int Grade { get; set; }

    public int Gold { get; set; }

    public int GoldPercent { get; set; }

    public int ItemCount { get; set; }

    public int ItemPercent { get; set; }

    public int Order { get; set; }
}
