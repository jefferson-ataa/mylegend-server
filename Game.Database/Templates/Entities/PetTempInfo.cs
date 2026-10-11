using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("PetTempInfo")]
[Index(nameof(TemplateId), IsUnique = true)]
public sealed class PetTempInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int TemplateId { get; set; }

    [MaxLength(100)]
    public string TemplateName { get; set; } = "";

    [MaxLength(100)]
    public string PetAvatar { get; set; } = "";

    public int PetType { get; set; }

    public int Quality { get; set; }

    public int Power { get; set; }

    public int Intel { get; set; }

    public int Physi { get; set; }

    public int Armor { get; set; }

    [MaxLength(100)]
    public string PowerApt { get; set; } = "";

    [MaxLength(100)]
    public string IntelApt { get; set; } = "";

    [MaxLength(100)]
    public string PhysiApt { get; set; } = "";

    [MaxLength(100)]
    public string ArmorApt { get; set; } = "";

    public int MaxHp { get; set; }

    public int GrowthRate { get; set; }

    public int FireResi { get; set; }

    public int WaterResi { get; set; }

    public int ElectResi { get; set; }

    public int WindResi { get; set; }

    public int DarkResi { get; set; }

    public int LightResi { get; set; }

    [MaxLength(100)]
    public string FollowSkills { get; set; } = "";

    [MaxLength(100)]
    public string ChangeSkills { get; set; } = "";

    public int DefaultSkills { get; set; }

    public int NeedGrade { get; set; }

    public int Description { get; set; }

    public int Property1 { get; set; }

    public int Property2 { get; set; }

    public int Property3 { get; set; }

    [MaxLength(100)]
    public string Property4 { get; set; } = "";

    [MaxLength(100)]
    public string Property5 { get; set; } = "";

    [MaxLength(100)]
    public string Property6 { get; set; } = "";
}
