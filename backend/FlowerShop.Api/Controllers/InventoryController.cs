using FlowerShop.Api.Authorization;
using FlowerShop.Application.Contracts;
using FlowerShop.Application.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FlowerShop.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/inventory")]
public sealed class InventoryController(
    IInventoryService inventoryService,
    InventorySettings settings) : ControllerBase
{
    [HttpGet("settings")]
    public ActionResult<InventorySettingsResponse> GetSettings() => Ok(new InventorySettingsResponse(settings.Enabled));

    [HttpGet("documents")]
    [PermissionAuthorize("materials")]
    public async Task<ActionResult<IReadOnlyList<InventoryDocumentResponse>>> GetDocuments(
        [FromQuery] int? materialId,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        CancellationToken cancellationToken) =>
        Ok(await inventoryService.GetDocumentsAsync(materialId, from, to, cancellationToken));

    [HttpPost("receipts")]
    [PermissionAuthorize("inventory-manage")]
    public async Task<ActionResult<InventoryDocumentResponse>> PostReceipt(
        [FromBody] InventoryReceiptRequest request,
        CancellationToken cancellationToken)
    {
        var result = await inventoryService.PostReceiptAsync(request, User.Identity?.Name ?? "system", cancellationToken);
        return result.Status == ApplicationResultStatus.ValidationError
            ? BadRequest(result.ErrorMessage)
            : Ok(result.Value);
    }

    [HttpPost("counts")]
    [PermissionAuthorize("inventory-adjust")]
    public async Task<ActionResult<InventoryDocumentResponse>> PostCount(
        [FromBody] InventoryCountRequest request,
        CancellationToken cancellationToken)
    {
        var result = await inventoryService.PostCountAsync(request, User.Identity?.Name ?? "system", cancellationToken);
        return result.Status switch
        {
            ApplicationResultStatus.NotFound => NotFound(),
            ApplicationResultStatus.ValidationError => BadRequest(result.ErrorMessage),
            _ => Ok(result.Value)
        };
    }

    [HttpPost("returns")]
    [PermissionAuthorize("inventory-manage")]
    public async Task<ActionResult<InventoryDocumentResponse>> PostReturn(
        [FromBody] InventoryReturnRequest request,
        CancellationToken cancellationToken)
    {
        var result = await inventoryService.PostReturnAsync(request, User.Identity?.Name ?? "system", cancellationToken);
        return result.Status == ApplicationResultStatus.ValidationError
            ? BadRequest(result.ErrorMessage)
            : Ok(result.Value);
    }
}
