using System.Security.Claims;
using System.Text;
using GAM106.Api.Common;
using GAM106.Api.Data;
using GAM106.Api.Middleware;
using GAM106.Api.Models;
using GAM106.Api.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default")!;
var jwtKey = builder.Configuration["Jwt:Key"]!;

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(connectionString, new MySqlServerVersion(new Version(8, 0, 40))));

builder.Services.AddScoped<IPasswordHasher<Player>, PasswordHasher<Player>>();
builder.Services.AddScoped<JwtTokenService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<PlayerService>();
builder.Services.AddScoped<AdminService>();

builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        // Luôn trả {"message"} tiếng Việt, kể cả lỗi binding do framework tạo ra.
        options.SuppressMapClientErrors = true;
        options.InvalidModelStateResponseFactory = _ =>
            new BadRequestObjectResult(new
            {
                message = "Dữ liệu đầu vào không hợp lệ. Vui lòng kiểm tra lại."
            });
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "GAM106 - Cửa hàng vật phẩm API",
        Version = "v1",
        Description = "API quản lý cửa hàng vật phẩm game. Đăng nhập để nhận cookie HttpOnly; dùng nút Authorize để thử API."
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Bearer. Nhập token sau khi đăng nhập, hoặc dùng cookie access_token.",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });

});

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew = TimeSpan.Zero
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                if (context.Request.Cookies.TryGetValue(AuthCookie.Name, out var token))
                    context.Token = token;
                return Task.CompletedTask;
            },
            OnTokenValidated = async context =>
            {
                var idValue = context.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var versionValue = context.Principal?.FindFirst("TokenVersion")?.Value;
                if (!int.TryParse(idValue, out var playerId) ||
                    !int.TryParse(versionValue, out var tokenVersion))
                {
                    context.Fail("Token không hợp lệ.");
                    return;
                }

                using var scope = context.HttpContext.RequestServices.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var player = await db.Players.AsNoTracking()
                    .FirstOrDefaultAsync(p => p.PlayerId == playerId);

                if (player == null || player.IsLocked || player.TokenVersion != tokenVersion)
                    context.Fail("Token đã hết hiệu lực.");
            },
            OnChallenge = async context =>
            {
                context.HandleResponse();
                var message = context.AuthenticateFailure is SecurityTokenExpiredException
                    ? "Token đã hết hạn. Vui lòng đăng nhập lại."
                    : "Vui lòng đăng nhập để sử dụng chức năng này.";
                await ApiExceptionMiddleware.WriteAsync(context.HttpContext, 401, message);
            },
            OnForbidden = async context =>
            {
                await ApiExceptionMiddleware.WriteAsync(context.HttpContext, 403,
                    "Bạn không có quyền sử dụng chức năng này.");
            }
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var db = services.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
    await DbSeeder.SeedAsync(db, services.GetRequiredService<IPasswordHasher<Player>>());
}

app.UseMiddleware<ApiExceptionMiddleware>();

app.UseStatusCodePages(async context =>
{
    var status = context.HttpContext.Response.StatusCode;
    if (status == 415) context.HttpContext.Response.StatusCode = 400;
    var message = status switch
    {
        415 => "Dữ liệu đầu vào không hợp lệ. Vui lòng kiểm tra lại.",
        401 => "Vui lòng đăng nhập để sử dụng chức năng này.",
        403 => "Bạn không có quyền sử dụng chức năng này.",
        404 => "Không tìm thấy tài nguyên yêu cầu.",
        409 => "Yêu cầu xung đột với dữ liệu hiện có.",
        _ => "Yêu cầu không hợp lệ."
    };
    context.HttpContext.Response.ContentType = "application/json; charset=utf-8";
    await context.HttpContext.Response.WriteAsJsonAsync(new { message });
});

// Swagger UI đi kèm chỉ chấp nhận openapi 3.0.0-3.0.3, trong khi serializer xuất 3.0.4.
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/swagger") &&
        context.Request.Path.Value?.EndsWith(".json", StringComparison.OrdinalIgnoreCase) == true)
    {
        var original = context.Response.Body;
        using var buffer = new MemoryStream();
        context.Response.Body = buffer;
        await next();
        buffer.Position = 0;
        using var reader = new StreamReader(buffer, Encoding.UTF8, leaveOpen: true);
        var json = (await reader.ReadToEndAsync())
            .Replace("\"openapi\":\"3.0.4\"", "\"openapi\":\"3.0.3\"")
            .Replace("\"openapi\": \"3.0.4\"", "\"openapi\": \"3.0.3\"");
        context.Response.Body = original;
        context.Response.ContentLength = Encoding.UTF8.GetByteCount(json);
        await context.Response.WriteAsync(json);
        return;
    }

    await next();
});

app.UseSwagger();
app.UseSwaggerUI();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
