# GAM106 – Cửa hàng vật phẩm (Web API)

API ASP.NET Core (C#) + Entity Framework Core + MySQL. CSDL tạo bằng Migration, tự migrate và tự tạo dữ liệu mẫu lúc khởi động.

## Chạy

1. Cài .NET SDK 11 và MySQL.
2. Sửa chuỗi kết nối trong `src/GAM106.Api/appsettings.json`:

   ```json
   "ConnectionStrings": {
     "Default": "Server=localhost;Port=3306;Database=cuahang_vatpham;User=root;Password=your_password;"
   }
   ```

   `Jwt:Key` có sẵn (>= 32 ký tự). Không cần User Secrets, biến môi trường hay lệnh thủ công nào khác.
3. Chạy: `dotnet run --project src/GAM106.Api/GAM106.Api.csproj`.

Dữ liệu mẫu: `admin` (Admin), `player1` … `player5`, mật khẩu `Abc@123`, mỗi người chơi 1000 Gold.

## Swagger

Mở `http://localhost:5199/swagger` (hoặc cổng in ra console nếu chạy không dùng launch profile).

- Đăng nhập qua `POST /api/auth/login`. Token được đặt trong cookie `access_token` với `HttpOnly = true`, `SameSite = Lax` và `Secure = true` khi chạy HTTPS. Token **không** nằm trong body.
- Khi mở Swagger cùng origin với API, trình duyệt tự gửi cookie; gọi tiếp API Player/Admin được luôn.
- Nếu dùng công cụ khác, dùng nút **Authorize** với scheme `Bearer` và dán token lấy từ header `Set-Cookie` trong DevTools. `Program.cs` đã có `AddSecurityDefinition("Bearer", ...)` cho cách này.
- Đăng xuất/đổi mật khẩu ghi đè cookie cùng tên với các thuộc tính cũ và `Expires` trong quá khứ; token cũ trả 401.

## Kết quả kiểm chứng phụ lục

| # | Tình huống | Kết quả thực tế |
|---|---|---|
| 1 | Player 1000 Gold mua 3 × vật phẩm 400 | 400 `Không đủ Gold.`; Gold 1000, Stock và kho giữ nguyên |
| 2a | Mua 5 khi Stock = 2 | 400 `Không đủ hàng.`; dữ liệu giữ nguyên |
| 2b | Mua vật phẩm `IsActive = false` | 400 `Vật phẩm hiện không được bán.`; dữ liệu giữ nguyên |
| 3 | Mua 2 rồi 3 cùng vật phẩm | 200, 200; kho 1 dòng cộng dồn, lịch sử thêm 2 dòng |
| 4 | Giữ 2 × vật phẩm giá 151, bán cả 2 | 200; Gold +150, Stock +2, dòng kho bị xóa |
| 5 | Đổi Price 200 → 300 rồi xem lịch sử | 200; `UnitPrice` cũ vẫn 200 |
| 6 | Xóa vật phẩm đã có người mua | 409 `Không thể xóa vật phẩm đã có lịch sử mua hoặc đang có người giữ.` |
| 7a | Admin gọi API mua | 403 `Bạn không có quyền sử dụng chức năng này.` |
| 7b | Player gọi API thêm vật phẩm | 403 `Bạn không có quyền sử dụng chức năng này.` |
| 7c | Chưa đăng nhập xem cửa hàng | 401 `Vui lòng đăng nhập để sử dụng chức năng này.` |
| 8 | Admin khóa Y đang đăng nhập, Y gọi API tiếp | 401; đăng nhập lại báo 403 `Tài khoản đã bị khóa.` |
| 9 | Đăng xuất rồi dùng token cũ | 401 |

Bổ sung: body thiếu/sai JSON → 400 `Dữ liệu đầu vào không hợp lệ. Vui lòng kiểm tra lại.`; sai đường dẫn → 404 `Không tìm thấy tài nguyên yêu cầu.`; trùng Username/ItemName → 409.

Muốn/bán dùng `UPDATE ... WHERE Stock >= @qty`, `Gold >= @cost`, `Quantity >= @qty` trong cùng transaction, nên Gold/Stock/Quantity không bao giờ âm. `PlayerId` luôn lấy từ claim của token, không nhận từ tham số.

## Ghi chú kỹ thuật

Provider MySQL dùng `Microting.EntityFrameworkCore.MySql` (fork MIT của Pomelo, target .NET 11/EF Core 11). Pomelo 9.0.0 mới nhất chỉ hỗ trợ EF Core 9, không tương thích mức 4 trên runtime .NET 11 có sẵn.
