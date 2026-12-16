using GAM106.Api.Common;
using GAM106.Api.Data;
using GAM106.Api.Dtos;
using GAM106.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GAM106.Api.Services;

public record LoginResult(string Token, string Username, string DisplayName, string Role);

public class AuthService
{
    private readonly AppDbContext _db;
    private readonly IPasswordHasher<Player> _hasher;
    private readonly JwtTokenService _jwt;

    public AuthService(AppDbContext db, IPasswordHasher<Player> hasher, JwtTokenService jwt)
    {
        _db = db;
        _hasher = hasher;
        _jwt = jwt;
    }

    public async Task<OkResponse> RegisterAsync(RegisterRequest request)
    {
        var username = request.Username.Trim();
        var duplicated = await _db.Players.AnyAsync(p => p.Username.ToLower() == username.ToLower());
        if (duplicated) throw new AppException(409, "Tên đăng nhập đã tồn tại.");

        var player = new Player
        {
            Username = username,
            DisplayName = request.DisplayName.Trim(),
            PasswordHash = _hasher.HashPassword(new Player(), request.Password),
            Gold = 1000,
            Role = AppRoles.Player,
            IsLocked = false,
            TokenVersion = 0
        };

        _db.Players.Add(player);
        await _db.SaveChangesAsync();
        return new OkResponse("Đăng ký tài khoản thành công.");
    }

    public async Task<LoginResult> LoginAsync(LoginRequest request)
    {
        var username = request.Username.Trim();
        var player = await _db.Players.FirstOrDefaultAsync(p => p.Username.ToLower() == username.ToLower());
        if (player == null || !Verify(player, request.Password))
            throw new AppException(401, "Tên đăng nhập hoặc mật khẩu không đúng.");

        if (player.IsLocked) throw new AppException(403, "Tài khoản đã bị khóa.");

        var token = _jwt.CreateToken(player);
        return new LoginResult(token, player.Username, player.DisplayName, player.Role);
    }

    public async Task<ProfileResponse> GetProfileAsync(int playerId)
    {
        var player = await _db.Players.AsNoTracking().FirstOrDefaultAsync(p => p.PlayerId == playerId);
        if (player == null) throw new AppException(401, "Tài khoản không tồn tại.");

        var total = await _db.Inventories.AsNoTracking()
            .Where(i => i.PlayerId == playerId)
            .SumAsync(i => i.Quantity);

        return new ProfileResponse(player.Username, player.DisplayName, player.Gold, player.Role, total);
    }

    public async Task<OkResponse> ChangePasswordAsync(int playerId, ChangePasswordRequest request)
    {
        var player = await _db.Players.FirstOrDefaultAsync(p => p.PlayerId == playerId);
        if (player == null) throw new AppException(401, "Tài khoản không tồn tại.");

        if (!Verify(player, request.CurrentPassword))
            throw new AppException(400, "Mật khẩu hiện tại không đúng.");

        if (request.NewPassword == request.CurrentPassword || Verify(player, request.NewPassword))
            throw new AppException(400, "Mật khẩu mới phải khác mật khẩu cũ.");

        player.PasswordHash = _hasher.HashPassword(player, request.NewPassword);
        player.TokenVersion++;
        await _db.SaveChangesAsync();
        return new OkResponse("Đổi mật khẩu thành công. Vui lòng đăng nhập lại.");
    }

    private bool Verify(Player player, string password)
    {
        try
        {
            return _hasher.VerifyHashedPassword(player, player.PasswordHash, password)
                   != PasswordVerificationResult.Failed;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    public async Task<OkResponse> LogoutAsync(int playerId)
    {
        var player = await _db.Players.FirstOrDefaultAsync(p => p.PlayerId == playerId);
        if (player == null) throw new AppException(401, "Tài khoản không tồn tại.");

        player.TokenVersion++;
        await _db.SaveChangesAsync();
        return new OkResponse("Đăng xuất thành công.");
    }
}
