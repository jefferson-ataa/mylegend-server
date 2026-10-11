using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Game.Database.Templates.Newbie;

[Table("NewbiePreloadResource")]
public sealed class NewbiePreloadResource
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int PreloadRowNumber { get; set; }

    [MaxLength(100)]
    public string Url { get; set; } = "";
}
