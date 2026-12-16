using GAM106.Api.Common;
using GAM106.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GAM106.Api.Data;

public static class DbSeeder
{
    private const string DefaultPassword = "Abc@123";

    public static async Task SeedAsync(AppDbContext db, IPasswordHasher<Player> hasher)
    {
        if (await db.Players.AnyAsync()) return;

        await using var transaction = await db.Database.BeginTransactionAsync();
        var hash = hasher.HashPassword(new Player(), DefaultPassword);

        var admin = new Player
        {
            Username = "admin",
            DisplayName = "Quản trị viên",
            PasswordHash = hash,
            Gold = 0,
            Role = AppRoles.Admin,
            IsLocked = false,
            TokenVersion = 0
        };

        var players = new List<Player>
        {
            NewPlayer("player1", "Nguyễn Văn A", hash),
            NewPlayer("player2", "Trần Thị B", hash),
            NewPlayer("player3", "Lê Văn C", hash),
            NewPlayer("player4", "Phạm Thị D", hash),
            NewPlayer("player5", "Hoàng Văn E", hash)
        };

        db.Players.Add(admin);
        db.Players.AddRange(players);
        await db.SaveChangesAsync();

        var items = new List<Item>
        {
            NewItem("Kiếm Sắt", ItemTypes.Weapon, 400, 10, true),
            NewItem("Áo Giáp Da", ItemTypes.Armor, 151, 10, true),
            NewItem("Thuốc Hồi Máu", ItemTypes.Potion, 200, 10, true),
            NewItem("Kiếm Gỗ", ItemTypes.Weapon, 50, 2, true),
            NewItem("Thuốc Hồi Mana", ItemTypes.Potion, 100, 0, true),
            NewItem("Áo Choàng Bí Ẩn", ItemTypes.Armor, 300, 5, false),
            NewItem("Rượu Sức Mạnh", ItemTypes.Potion, 80, 20, true),
            NewItem("Khiên Thép", ItemTypes.Armor, 250, 8, true)
        };

        db.Items.AddRange(items);
        await db.SaveChangesAsync();

        var now = DateTime.UtcNow;

        // Hai người chơi có kho và lịch sử mua khớp với kho.
        db.Inventories.Add(new Inventory { PlayerId = players[0].PlayerId, ItemId = items[2].ItemId, Quantity = 2 });
        db.Purchases.Add(new Purchase
        {
            PlayerId = players[0].PlayerId,
            ItemId = items[2].ItemId,
            Quantity = 2,
            UnitPrice = items[2].Price,
            TotalPrice = items[2].Price * 2,
            CreatedAt = now.AddDays(-2)
        });

        db.Inventories.Add(new Inventory { PlayerId = players[1].PlayerId, ItemId = items[6].ItemId, Quantity = 3 });
        db.Purchases.Add(new Purchase
        {
            PlayerId = players[1].PlayerId,
            ItemId = items[6].ItemId,
            Quantity = 3,
            UnitPrice = items[6].Price,
            TotalPrice = items[6].Price * 3,
            CreatedAt = now.AddDays(-1)
        });

        // Đề yêu cầu mọi người chơi có sẵn 1000 Gold.
        foreach (var player in players) player.Gold = 1000;

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private static Player NewPlayer(string username, string displayName, string hash) => new()
    {
        Username = username,
        DisplayName = displayName,
        PasswordHash = hash,
        Gold = 1000,
        Role = AppRoles.Player,
        IsLocked = false,
        TokenVersion = 0
    };

    private static Item NewItem(string name, string type, int price, int stock, bool active) => new()
    {
        ItemName = name,
        Type = type,
        Price = price,
        Stock = stock,
        IsActive = active
    };
}
