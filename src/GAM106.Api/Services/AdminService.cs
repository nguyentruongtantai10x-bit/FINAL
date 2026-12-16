using GAM106.Api.Common;
using GAM106.Api.Data;
using GAM106.Api.Dtos;
using GAM106.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GAM106.Api.Services;

public class AdminService
{
    private readonly AppDbContext _db;

    public AdminService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<AdminItemResponse>> GetItemsAsync(string? search)
    {
        var query = _db.Items.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var keyword = search.Trim();
            query = query.Where(i => i.ItemName.Contains(keyword));
        }

        return await query.OrderBy(i => i.ItemId)
            .Select(i => new AdminItemResponse(
                i.ItemId, i.ItemName, i.Type, i.Price, i.Stock, i.IsActive))
            .ToListAsync();
    }

    public async Task<OkResponse> CreateItemAsync(CreateItemRequest request)
    {
        var name = request.ItemName.Trim();
        if (!ItemTypes.IsValid(request.Type)) throw new AppException(400, "Loại vật phẩm không hợp lệ.");

        var duplicated = await _db.Items.AnyAsync(i => i.ItemName.ToLower() == name.ToLower());
        if (duplicated) throw new AppException(409, "Tên vật phẩm đã tồn tại.");

        _db.Items.Add(new Item
        {
            ItemName = name,
            Type = request.Type,
            Price = request.Price,
            Stock = request.Stock,
            IsActive = true
        });

        await _db.SaveChangesAsync();
        return new OkResponse("Thêm vật phẩm thành công.");
    }

    public async Task<OkResponse> UpdateItemAsync(int itemId, UpdateItemRequest request)
    {
        var item = await _db.Items.FirstOrDefaultAsync(i => i.ItemId == itemId);
        if (item == null) throw new AppException(404, "Vật phẩm không tồn tại.");

        item.Price = request.Price;
        item.Stock = request.Stock;
        item.IsActive = request.IsActive;
        await _db.SaveChangesAsync();
        return new OkResponse("Cập nhật vật phẩm thành công.");
    }

    public async Task<OkResponse> DeleteItemAsync(int itemId)
    {
        var item = await _db.Items.FirstOrDefaultAsync(i => i.ItemId == itemId);
        if (item == null) throw new AppException(404, "Vật phẩm không tồn tại.");

        var hasHistory = await _db.Purchases.AnyAsync(p => p.ItemId == itemId);
        var isHeld = await _db.Inventories.AnyAsync(i => i.ItemId == itemId);
        if (hasHistory || isHeld)
            throw new AppException(409, "Không thể xóa vật phẩm đã có lịch sử mua hoặc đang có người giữ.");

        _db.Items.Remove(item);
        await _db.SaveChangesAsync();
        return new OkResponse("Xóa vật phẩm thành công.");
    }

    public async Task<List<AdminPlayerResponse>> GetPlayersAsync(string? search)
    {
        var query = _db.Players.AsNoTracking().Where(p => p.Role == AppRoles.Player);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var keyword = search.Trim();
            query = query.Where(p => p.Username.Contains(keyword));
        }

        return await query.OrderBy(p => p.PlayerId)
            .Select(p => new AdminPlayerResponse(
                p.PlayerId, p.Username, p.DisplayName, p.Gold, p.IsLocked))
            .ToListAsync();
    }

    public async Task<OkResponse> SetLockAsync(int playerId, LockRequest request)
    {
        var player = await _db.Players.FirstOrDefaultAsync(p => p.PlayerId == playerId);
        if (player == null) throw new AppException(404, "Người chơi không tồn tại.");
        if (player.Role == AppRoles.Admin)
            throw new AppException(400, "Không thể khóa tài khoản Admin.");

        player.IsLocked = request.IsLocked;
        await _db.SaveChangesAsync();
        return new OkResponse(request.IsLocked
            ? "Khóa tài khoản người chơi thành công."
            : "Mở khóa tài khoản người chơi thành công.");
    }
}
