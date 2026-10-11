using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("MapNodeInfo")]
[Index(nameof(Id), IsUnique = true)]
public sealed class MapNodeInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int Id { get; set; }

    public int MapId { get; set; }

    [MaxLength(100)]
    public string NodeName { get; set; } = "";

    public int MasterType { get; set; }

    public int SonType { get; set; }

    [MaxLength(2000)]
    public string Dialogue { get; set; } = "";

    public int PosX { get; set; }

    public int PosY { get; set; }

    public int BackPosX { get; set; }

    public int BackPosY { get; set; }

    public int FixX { get; set; }

    public int FixY { get; set; }

    public int MoveToMapId { get; set; }

    public int MoveToNodeId { get; set; }

    [MaxLength(100)]
    public string PatrolPos { get; set; } = "";

    [MaxLength(400)]
    public string BornPoints { get; set; } = "";

    public int NameColor { get; set; }

    public int SizeType { get; set; }

    public int Toward { get; set; }

    public int Resource { get; set; }

    public int HandlerRange { get; set; }

    public int Param1 { get; set; }

    public int Param2 { get; set; }

    [MaxLength(400)]
    public string Param3 { get; set; } = "";

    [MaxLength(100)]
    public string Param4 { get; set; } = "";

    [MaxLength(2000)]
    public string Param5 { get; set; } = "";

    public int Sort { get; set; }
}
