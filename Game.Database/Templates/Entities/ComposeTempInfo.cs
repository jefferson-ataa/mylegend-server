using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("ComposeTempInfo")]
[Index(nameof(Id), IsUnique = true)]
public sealed class ComposeTempInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int Id { get; set; }

    public int Types { get; set; }

    public int Material1 { get; set; }

    public int Count1 { get; set; }

    public int Material2 { get; set; }

    public int Count2 { get; set; }

    public int Material3 { get; set; }

    public int Count3 { get; set; }

    public int Material4 { get; set; }

    public int Count4 { get; set; }

    public int NeedMinLevel { get; set; }

    public int NeedBuildingTemp { get; set; }

    public int NewMaterial { get; set; }

    public int Counts { get; set; }

    public int NeedGold { get; set; }
}
