using System.ComponentModel.DataAnnotations;

namespace GAM106.Api.Models;

public class Player
{
    public int PlayerId { get; set; }

    [MaxLength(20)]
    public string Username { get; set; } = null!;

    [MaxLength(50)]
    public string DisplayName { get; set; } = null!;

    [MaxLength(255)]
    public string PasswordHash { get; set; } = null!;

    public int Gold { get; set; }

    [MaxLength(10)]
    public string Role { get; set; } = null!;

    public bool IsLocked { get; set; }

    // Mức 4: cột được phép thêm để thu hồi token.
    public int TokenVersion { get; set; }

    public ICollection<Inventory> Inventories { get; set; } = new List<Inventory>();
    public ICollection<Purchase> Purchases { get; set; } = new List<Purchase>();
}
