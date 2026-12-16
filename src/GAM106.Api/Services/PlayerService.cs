using GAM106.Api.Common;
using GAM106.Api.Data;
using GAM106.Api.Dtos;
using GAM106.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GAM106.Api.Services;

public class PlayerService
{
    private readonly AppDbContext _db;

    public PlayerService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<ShopItemResponse>> GetShopAsync(string? search, string? type)
    {
        var query = _db.Items.AsNoTracking().Where(i => i.IsActive);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var keyword = search.Trim();
            query = query.Where(i => i.ItemName.Contains(keyword));
        }

        if (!string.IsNullOrWhiteSpace(type))
        {
            var value = type.Trim();
            if (!ItemTypes.IsValid(value)) throw new AppException(400, "Loại vật phẩm không hợp lệ.");
            query = query.Where(i => i.Type == value);
        }

        return await query.OrderBy(i => i.Price)
            .Select(i => new ShopItemResponse(i.ItemId, i.ItemName, i.Type, i.Price, i.Stock))
            .ToListAsync();
    }

    public async Task<BuyResponse> BuyAsync(int playerId, BuyRequest request)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

        if (!await _db.Players.AnyAsync(p => p.PlayerId == playerId))
            throw new AppException(404, "Người chơi không tồn tại.");

        var item = await _db.Items.AsNoTracking()
            .FirstOrDefaultAsync(i => i.ItemId == request.ItemId);
        if (item == null) throw new AppException(404, "Vật phẩm không tồn tại.");
        if (!item.IsActive) throw new AppException(400, "Vật phẩm hiện không được bán.");

        var cost = item.Price * request.Quantity;

        // UPDATE có điều kiện: không bao giờ trừ Stock/Gold thành số âm.
        var stockRows = await _db.Database.ExecuteSqlAsync(
            $@"UPDATE Item SET Stock = Stock - {request.Quantity}
               WHERE ItemId = {request.ItemId} AND Stock >= {request.Quantity} AND IsActive = 1");
        if (stockRows == 0) throw new AppException(400, "Không đủ hàng.");

        var goldRows = await _db.Database.ExecuteSqlAsync(
            $@"UPDATE Player SET Gold = Gold - {cost}
               WHERE PlayerId = {playerId} AND Gold >= {cost}");
        if (goldRows == 0) throw new AppException(400, "Không đủ Gold.");

        var inventory = await _db.Inventories
            .FirstOrDefaultAsync(i => i.PlayerId == playerId && i.ItemId == request.ItemId);
        if (inventory == null)
        {
            inventory = new Inventory
            {
                PlayerId = playerId,
                ItemId = request.ItemId,
                Quantity = request.Quantity
            };
            _db.Inventories.Add(inventory);
        }
        else
        {
            inventory.Quantity += request.Quantity;
        }

        _db.Purchases.Add(new Purchase
        {
            PlayerId = playerId,
            ItemId = request.ItemId,
            Quantity = request.Quantity,
            UnitPrice = item.Price,
            TotalPrice = cost,
            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        var goldRemaining = await _db.Players.AsNoTracking()
            .Where(p => p.PlayerId == playerId)
            .Select(p => p.Gold)
            .SingleAsync();
        return new BuyResponse(goldRemaining, inventory.Quantity);
    }

    public async Task<List<InventoryResponse>> GetInventoryAsync(int playerId)
    {
        return await (from inv in _db.Inventories.AsNoTracking().Where(i => i.PlayerId == playerId)
                      join item in _db.Items.AsNoTracking() on inv.ItemId equals item.ItemId
                      orderby item.ItemName
                      select new InventoryResponse(item.ItemId, item.ItemName, item.Type, inv.Quantity))
            .ToListAsync();
    }

    public async Task<OkResponse> SellAsync(int playerId, SellRequest request)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

        if (!await _db.Players.AnyAsync(p => p.PlayerId == playerId))
            throw new AppException(404, "Người chơi không tồn tại.");

        var item = await _db.Items.AsNoTracking()
            .FirstOrDefaultAsync(i => i.ItemId == request.ItemId);
        if (item == null) throw new AppException(404, "Vật phẩm không tồn tại.");

        // UPDATE có điều kiện: chỉ bán khi kho thực sự đủ số lượng.
        var rows = await _db.Database.ExecuteSqlAsync(
            $@"UPDATE Inventory SET Quantity = Quantity - {request.Quantity}
               WHERE PlayerId = {playerId} AND ItemId = {request.ItemId} AND Quantity >= {request.Quantity}");
        if (rows == 0) throw new AppException(400, "Số lượng bán vượt quá số lượng đang có.");

        var refund = (item.Price / 2) * request.Quantity;
        await _db.Database.ExecuteSqlAsync(
            $"UPDATE Player SET Gold = Gold + {refund} WHERE PlayerId = {playerId}");
        await _db.Database.ExecuteSqlAsync(
            $"UPDATE Item SET Stock = Stock + {request.Quantity} WHERE ItemId = {request.ItemId}");

        var remaining = await _db.Inventories.AsNoTracking()
            .Where(i => i.PlayerId == playerId && i.ItemId == request.ItemId)
            .Select(i => i.Quantity)
            .SingleOrDefaultAsync();
        if (remaining == 0)
            await _db.Database.ExecuteSqlAsync(
                $"DELETE FROM Inventory WHERE PlayerId = {playerId} AND ItemId = {request.ItemId}");

        await transaction.CommitAsync();
        return new OkResponse("Bán lại vật phẩm thành công.");
    }

    public async Task<List<PurchaseHistoryResponse>> GetHistoryAsync(int playerId)
    {
        return await _db.Purchases.AsNoTracking()
            .Where(p => p.PlayerId == playerId)
            .Include(p => p.Item)
            .OrderByDescending(p => p.CreatedAt)
            .ThenByDescending(p => p.PurchaseId)
            .Select(p => new PurchaseHistoryResponse(
                p.Item.ItemName, p.Quantity, p.UnitPrice, p.TotalPrice, p.CreatedAt))
            .ToListAsync();
    }
}
