using FlowerShop.Api.Authorization;
using FlowerShop.Application.Contracts;
using FlowerShop.Application.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FlowerShop.Api.Controllers;

[ApiController]
[Authorize]
[PermissionAuthorize("cash-transactions")]
[Route("api/cash-transaction-tags")]
public sealed class CashTransactionTagsController(ICashTransactionTagService tagService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CashTransactionTagResponse>>> GetAll(
        [FromQuery] string? type, CancellationToken cancellationToken) =>
        Ok(await tagService.GetAllAsync(type, cancellationToken));

    [HttpPost]
    public async Task<ActionResult<CashTransactionTagResponse>> Create(
        [FromBody] CashTransactionTagCreateRequest request, CancellationToken cancellationToken)
    {
        var result = await tagService.CreateAsync(request, cancellationToken);
        return result.Status == ApplicationResultStatus.ValidationError
            ? BadRequest(result.ErrorMessage)
            : Ok(result.Value);
    }

    [HttpPut("{id:int}/color")]
    public async Task<ActionResult<CashTransactionTagResponse>> UpdateColor(
        int id, [FromBody] CashTransactionTagColorRequest request, CancellationToken cancellationToken)
    {
        var result = await tagService.UpdateColorAsync(id, request, cancellationToken);
        return result.Status switch
        {
            ApplicationResultStatus.NotFound => NotFound(),
            ApplicationResultStatus.ValidationError => BadRequest(result.ErrorMessage),
            _ => Ok(result.Value)
        };
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<CashTransactionTagResponse>> Update(
        int id, [FromBody] CashTransactionTagUpdateRequest request, CancellationToken cancellationToken)
    {
        var result = await tagService.UpdateAsync(id, request, cancellationToken);
        return result.Status switch
        {
            ApplicationResultStatus.NotFound => NotFound(),
            ApplicationResultStatus.ValidationError => BadRequest(result.ErrorMessage),
            _ => Ok(result.Value)
        };
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var result = await tagService.DeleteAsync(id, cancellationToken);
        return result.Status switch
        {
            ApplicationResultStatus.NotFound => NotFound(),
            ApplicationResultStatus.ValidationError => BadRequest(result.ErrorMessage),
            _ => NoContent()
        };
    }
}
