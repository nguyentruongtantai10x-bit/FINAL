using System.Security.Claims;

namespace GAM106.Api.Common;

public static class UserContext
{
    public static int GetPlayerId(ClaimsPrincipal user)
    {
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (int.TryParse(value, out var id) && id > 0) return id;
        throw new AppException(401, "Vui lòng đăng nhập để sử dụng chức năng này.");
    }
}
