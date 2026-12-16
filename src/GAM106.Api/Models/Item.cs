using System.ComponentModel.DataAnnotations;

namespace GAM106.Api.Models;

public class Item
{
    public int ItemId { get; set; }

    [MaxLength(50)]
    public string ItemName { get; set; } = null!;

    [MaxLength(10)]
    public string Type { get; set; } = null!;

    public int Price { get; set; }
    public int Stock { get; set; }
    public bool IsActive { get; set; }

    public ICollection<Inventory> Inventories { get; set; } = new List<Inventory>();
    public ICollection<Purchase> Purchases { get; set; } = new List<Purchase>();
}
