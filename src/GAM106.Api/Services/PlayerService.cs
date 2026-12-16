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

        var player = await _db.Players.FirstOrDefaultAsync(p => p.PlayerId == playerId);
        if (player == null) throw new AppException(401, "Tài khoản không tồn tại.");

        var item = await _db.Items.FirstOrDefaultAsync(i => i.ItemId == request.ItemId);
        if (item == null) throw new AppException(404, "Vật phẩm không tồn tại.");
        if (!item.IsActive) throw new AppException(400, "Vật phẩm hiện không được bán.");
        if (item.Stock < request.Quantity) throw new AppException(409, "Số lượng tồn kho không đủ.");

        var cost = item.Price * request.Quantity;
        if (player.Gold < cost) throw new AppException(409, "Gold không đủ để mua vật phẩm.");

        player.Gold -= cost;
        item.Stock -= request.Quantity;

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
        return new BuyResponse(player.Gold, inventory.Quantity);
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

        var player = await _db.Players.FirstOrDefaultAsync(p => p.PlayerId == playerId);
        if (player == null) throw new AppException(401, "Tài khoản không tồn tại.");

        var inventory = await _db.Inventories
            .Include(i => i.Item)
            .FirstOrDefaultAsync(i => i.PlayerId == playerId && i.ItemId == request.ItemId);
        if (inventory == null) throw new AppException(409, "Bạn không có vật phẩm này trong kho.");
        if (request.Quantity > inventory.Quantity)
            throw new AppException(409, "Số lượng bán vượt quá số lượng đang có.");

        // Làm tròn xuống theo từng cái, sau đó nhân số lượng.
        var refund = (inventory.Item.Price / 2) * request.Quantity;
        player.Gold += refund;
        inventory.Item.Stock += request.Quantity;
        inventory.Quantity -= request.Quantity;
        if (inventory.Quantity == 0) _db.Inventories.Remove(inventory);

        await _db.SaveChangesAsync();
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
