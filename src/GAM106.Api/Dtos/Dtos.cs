using System.ComponentModel.DataAnnotations;

namespace GAM106.Api.Dtos;

// ---------- Request ----------

public class RegisterRequest
{
    [Required(ErrorMessage = "Tên đăng nhập là bắt buộc.")]
    [StringLength(20, MinimumLength = 4, ErrorMessage = "Tên đăng nhập phải từ 4 đến 20 ký tự.")]
    [RegularExpression("^[a-zA-Z0-9]+$", ErrorMessage = "Tên đăng nhập chỉ được chứa chữ cái không dấu và chữ số.")]
    public string Username { get; set; } = null!;

    [Required(ErrorMessage = "Mật khẩu là bắt buộc.")]
    [MinLength(6, ErrorMessage = "Mật khẩu phải có ít nhất 6 ký tự.")]
    public string Password { get; set; } = null!;

    [Required(ErrorMessage = "Tên hiển thị là bắt buộc.")]
    [MaxLength(50, ErrorMessage = "Tên hiển thị tối đa 50 ký tự.")]
    public string DisplayName { get; set; } = null!;
}

public class LoginRequest
{
    [Required(ErrorMessage = "Tên đăng nhập là bắt buộc.")]
    public string Username { get; set; } = null!;

    [Required(ErrorMessage = "Mật khẩu là bắt buộc.")]
    public string Password { get; set; } = null!;
}

public class ChangePasswordRequest
{
    [Required(ErrorMessage = "Mật khẩu hiện tại là bắt buộc.")]
    public string CurrentPassword { get; set; } = null!;

    [Required(ErrorMessage = "Mật khẩu mới là bắt buộc.")]
    [MinLength(6, ErrorMessage = "Mật khẩu mới phải có ít nhất 6 ký tự.")]
    public string NewPassword { get; set; } = null!;
}

public class BuyRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "ItemId phải lớn hơn 0.")]
    public int ItemId { get; set; }

    [Range(1, 99, ErrorMessage = "Số lượng mua phải từ 1 đến 99.")]
    public int Quantity { get; set; }
}

public class SellRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "ItemId phải lớn hơn 0.")]
    public int ItemId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Số lượng bán phải lớn hơn 0.")]
    public int Quantity { get; set; }
}

public class CreateItemRequest
{
    [Required(ErrorMessage = "Tên vật phẩm là bắt buộc.")]
    [MaxLength(50, ErrorMessage = "Tên vật phẩm tối đa 50 ký tự.")]
    public string ItemName { get; set; } = null!;

    [Required(ErrorMessage = "Loại vật phẩm là bắt buộc.")]
    public string Type { get; set; } = null!;

    [Range(1, 100000, ErrorMessage = "Giá phải từ 1 đến 100000.")]
    public int Price { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "Tồn kho không được âm.")]
    public int Stock { get; set; }
}

public class UpdateItemRequest
{
    [Range(1, 100000, ErrorMessage = "Giá phải từ 1 đến 100000.")]
    public int Price { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "Tồn kho không được âm.")]
    public int Stock { get; set; }

    public bool IsActive { get; set; }
}

public class LockRequest
{
    public bool IsLocked { get; set; }
}

// ---------- Response (DTO only, never entity) ----------

public record OkResponse(string Message);

public record ProfileResponse(
    string Username,
    string DisplayName,
    int Gold,
    string Role,
    int TotalQuantity);

public record ShopItemResponse(
    int ItemId,
    string ItemName,
    string Type,
    int Price,
    int Stock);

public record BuyResponse(int GoldRemaining, int QuantityOwned);

public record InventoryResponse(
    int ItemId,
    string ItemName,
    string Type,
    int Quantity);

public record PurchaseHistoryResponse(
    string ItemName,
    int Quantity,
    int UnitPrice,
    int TotalPrice,
    DateTime CreatedAt);

public record AdminItemResponse(
    int ItemId,
    string ItemName,
    string Type,
    int Price,
    int Stock,
    bool IsActive);

public record AdminPlayerResponse(
    int PlayerId,
    string Username,
    string DisplayName,
    int Gold,
    bool IsLocked);
