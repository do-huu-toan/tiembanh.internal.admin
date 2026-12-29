using FlowerShop.Api.Authorization;
using FlowerShop.Application.Contracts;
using FlowerShop.Application.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FlowerShop.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/materials")]
public sealed class MaterialsController(IInventoryService inventoryService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<MaterialResponse>>> GetAll(
        [FromQuery] string? keyword,
        [FromQuery] bool includeInactive,
        CancellationToken cancellationToken) =>
        Ok(await inventoryService.GetMaterialsAsync(keyword, includeInactive, cancellationToken));

    [HttpPost]
    [PermissionAuthorize("materials-manage")]
    public async Task<ActionResult<MaterialResponse>> Create(
        [FromBody] MaterialUpsertRequest request,
        CancellationToken cancellationToken)
    {
        var result = await inventoryService.CreateMaterialAsync(request, cancellationToken);
        return result.Status == ApplicationResultStatus.ValidationError
            ? BadRequest(result.ErrorMessage)
            : Ok(result.Value);
    }

    [HttpGet("{id:int}/reservations")]
    [PermissionAuthorize("materials")]
    public async Task<ActionResult<IReadOnlyList<MaterialReservationResponse>>> GetReservations(
        int id,
        CancellationToken cancellationToken)
    {
        var result = await inventoryService.GetReservationsAsync(id, cancellationToken);
        return result.Status == ApplicationResultStatus.NotFound ? NotFound() : Ok(result.Value);
    }

    [HttpPut("{id:int}")]
    [PermissionAuthorize("materials-manage")]
    public async Task<ActionResult<MaterialResponse>> Update(
        int id,
        [FromBody] MaterialUpsertRequest request,
        CancellationToken cancellationToken)
    {
        var result = await inventoryService.UpdateMaterialAsync(id, request, cancellationToken);
        return result.Status switch
        {
            ApplicationResultStatus.NotFound => NotFound(),
            ApplicationResultStatus.ValidationError => BadRequest(result.ErrorMessage),
            _ => Ok(result.Value)
        };
    }
}
