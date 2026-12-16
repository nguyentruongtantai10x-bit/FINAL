using GAM106.Api.Common;
using GAM106.Api.Dtos;
using GAM106.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GAM106.Api.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = AppRoles.Admin)]
[Produces("application/json")]
public class AdminController : ControllerBase
{
    private readonly AdminService _service;

    public AdminController(AdminService service)
    {
        _service = service;
    }

    [HttpGet("items")]
    public async Task<IActionResult> Items([FromQuery] string? search)
        => Ok(await _service.GetItemsAsync(search));

    [HttpPost("items")]
    public async Task<IActionResult> CreateItem([FromBody] CreateItemRequest request)
        => Ok(await _service.CreateItemAsync(request));

    [HttpPut("items/{itemId:int}")]
    public async Task<IActionResult> UpdateItem(int itemId, [FromBody] UpdateItemRequest request)
        => Ok(await _service.UpdateItemAsync(itemId, request));

    [HttpDelete("items/{itemId:int}")]
    public async Task<IActionResult> DeleteItem(int itemId)
        => Ok(await _service.DeleteItemAsync(itemId));

    [HttpGet("players")]
    public async Task<IActionResult> Players([FromQuery] string? search)
        => Ok(await _service.GetPlayersAsync(search));

    [HttpPut("players/{playerId:int}/lock")]
    public async Task<IActionResult> SetLock(int playerId, [FromBody] LockRequest request)
        => Ok(await _service.SetLockAsync(playerId, request));
}
