namespace GAM106.Api.Models;

public class Purchase
{
    public int PurchaseId { get; set; }

    public int PlayerId { get; set; }
    public Player Player { get; set; } = null!;

    public int ItemId { get; set; }
    public Item Item { get; set; } = null!;

    public int Quantity { get; set; }
    public int UnitPrice { get; set; }
    public int TotalPrice { get; set; }
    public DateTime CreatedAt { get; set; }
}
