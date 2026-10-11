using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Templates.Entities;

[Table("ShopTempInfo")]
[Index(nameof(Id), IsUnique = true)]
public sealed class ShopTempInfo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int RowNumber { get; set; }

    public int Id { get; set; }

    public int ShopType { get; set; }

    public int Area { get; set; }

    public int ItemId { get; set; }

    public int Point { get; set; }

    public int GiftToken { get; set; }

    public int Gold { get; set; }

    public int ConsortiaOffer { get; set; }

    public int Honor { get; set; }

    public int NeedGrades { get; set; }

    public int MazeCoin { get; set; }

    public int MazeLayers { get; set; }

    public int MazeLayers2 { get; set; }

    public int NeedConsortiaLevels { get; set; }

    public int NeedMinVip { get; set; }

    public int VIP0Count { get; set; }

    public int VIP1Count { get; set; }

    public int VIP2Count { get; set; }

    public int VIP3Count { get; set; }

    public int VIP4Count { get; set; }

    public int VIP5Count { get; set; }

    public int VIP6Count { get; set; }

    public int FirstPrice { get; set; }

    public int Discount { get; set; }

    public int Price { get; set; }

    public int Sort { get; set; }

    public bool IsHot { get; set; }

    public int Labels { get; set; }

    public int ValidDate { get; set; }

    public int NeedGeste { get; set; }

    public int Rands { get; set; }

    public int Score { get; set; }

    public int LordsScore { get; set; }

    public int NeedItem { get; set; }

    public int MineScore { get; set; }

    public int NeedMinGrade { get; set; }

    public int NeedMaxGrade { get; set; }
}
