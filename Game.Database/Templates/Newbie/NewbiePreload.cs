using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Game.Database.Templates.Newbie;

[Table("NewbiePreload")]
public sealed class NewbiePreload
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int FromId { get; set; }

    public int ToId { get; set; }
}
