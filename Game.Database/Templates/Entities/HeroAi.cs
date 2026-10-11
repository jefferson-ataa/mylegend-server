using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("HeroAi")]
[Index(nameof(ID), IsUnique = true)]
public sealed class HeroAi
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int ID { get; set; }

    [MaxLength(400)]
    public string Skills { get; set; } = "";

    public int CrazySkill { get; set; }

    public int BottomSkill { get; set; }

    [MaxLength(400)]
    public string BottomSkills { get; set; } = "";

    public int DeadSkill { get; set; }

    public int LessHpSkill { get; set; }

    public int AngrySkill { get; set; }

    public int AwakenSkill { get; set; }

    [MaxLength(100)]
    public string Soldiers { get; set; } = "";
}
