using MiniOrm.Attributes;

namespace MiniOrm.Models;

[Table("orders")]
public class Order
{
    [PrimaryKey] public int Id { get; set; }
    [Column("product_id")]   public int ProductId   { get; set; }
    [Column("quantity")]     public int Quantity     { get; set; }
    [Column("total_price")]  public decimal TotalPrice { get; set; }
    [Column("ordered_at")]   public DateTime OrderedAt { get; set; }
    [Column("notes")]        public string? Notes    { get; set; }  // nullable string
}