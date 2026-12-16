using GAM106.Api.Common;
using GAM106.Api.Dtos;
using GAM106.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GAM106.Api.Controllers;

[ApiController]
[Route("api/player")]
[Authorize(Roles = AppRoles.Player)]
[Produces("application/json")]
public class PlayerController : ControllerBase
{
    private readonly PlayerService _service;

    public PlayerController(PlayerService service)
    {
        _service = service;
    }

    [HttpGet("shop")]
    public async Task<IActionResult> Shop([FromQuery] string? search, [FromQuery] string? type)
        => Ok(await _service.GetShopAsync(search, type));

    [HttpPost("buy")]
    public async Task<IActionResult> Buy([FromBody] BuyRequest request)
        => Ok(await _service.BuyAsync(UserContext.GetPlayerId(User), request));

    [HttpGet("inventory")]
    public async Task<IActionResult> Inventory()
        => Ok(await _service.GetInventoryAsync(UserContext.GetPlayerId(User)));

    [HttpPost("sell")]
    public async Task<IActionResult> Sell([FromBody] SellRequest request)
        => Ok(await _service.SellAsync(UserContext.GetPlayerId(User), request));

    [HttpGet("history")]
    public async Task<IActionResult> History()
        => Ok(await _service.GetHistoryAsync(UserContext.GetPlayerId(User)));
}
