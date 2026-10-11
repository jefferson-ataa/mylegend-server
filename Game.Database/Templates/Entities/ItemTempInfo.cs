using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("ItemTempInfo")]
[Index(nameof(TemplateId), IsUnique = true)]
public sealed class ItemTempInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int TemplateId { get; set; }

    public int MasterType { get; set; }

    public int SonType { get; set; }

    public int Sexs { get; set; }

    public int NeedGrades { get; set; }

    public int MaxCount { get; set; }

    [MaxLength(100)]
    public string TemplateName { get; set; } = "";

    [MaxLength(100)]
    public string Job { get; set; } = "";

    public int Power { get; set; }

    public int Agility { get; set; }

    public int Intellect { get; set; }

    public int Captain { get; set; }

    public int Attack { get; set; }

    public int Defence { get; set; }

    public int Physique { get; set; }

    public int MagicAttack { get; set; }

    public int MagicDefence { get; set; }

    public int ForceHit { get; set; }

    public int Parry { get; set; }

    public int Live { get; set; }

    public int Conat { get; set; }

    public int Refresh { get; set; }

    public int Property1 { get; set; }

    public int Property2 { get; set; }

    public int Property3 { get; set; }

    public int Property4 { get; set; }

    public int Property5 { get; set; }

    public int Property6 { get; set; }

    [MaxLength(100)]
    public string Icon { get; set; } = "";

    [MaxLength(2000)]
    public string Description { get; set; } = "";

    public int Profile { get; set; }

    public int SellGold { get; set; }

    [MaxLength(100)]
    public string DefaultSkill { get; set; } = "";

    [MaxLength(100)]
    public string Avata { get; set; } = "";

    public int StrengthenMax { get; set; }

    public int RandomSkillCount { get; set; }

    public int SuiteId { get; set; }

    public int StartingPrice { get; set; }

    public int TransformId { get; set; }

    public bool IsCanBatch { get; set; }

    public int Strength { get; set; }

    public int Tenacity { get; set; }

    public int ReduceResi { get; set; }

    public int FireResi { get; set; }

    public int WaterResi { get; set; }

    public int ElectResi { get; set; }

    public int WindResi { get; set; }

    public int DarkResi { get; set; }

    public int LightResi { get; set; }
}
