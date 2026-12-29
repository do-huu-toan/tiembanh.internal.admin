using FlowerShop.Api.Authorization;
using FlowerShop.Application.Contracts;
using FlowerShop.Application.Dtos;
using FlowerShop.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FlowerShop.Api.Controllers;

[ApiController]
[Authorize]
[PermissionAuthorize("cash-transactions")]
[Route("api/[controller]")]
[Route("api/cash-transactions")]
public class CashTransactionsController(
    ICashTransactionService cashTransactionService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<CashTransaction>>> GetAll(
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] string? type,
        [FromQuery] int[]? tagIds,
        CancellationToken cancellationToken)
    {
        return Ok(await cashTransactionService.GetAllAsync(
            fromDate,
            toDate,
            type,
            tagIds,
            cancellationToken));
    }

    [HttpGet("paged")]
    public async Task<ActionResult<PagedResponse<CashTransaction>>> GetPage(
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] string? type,
        [FromQuery] int[]? tagIds,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        return Ok(await cashTransactionService.GetPageAsync(
            fromDate,
            toDate,
            type,
            tagIds,
            page,
            pageSize,
            cancellationToken));
    }

    [HttpGet("tag-summary")]
    public async Task<ActionResult<CashTransactionTagSummaryResponse>> GetTagSummary(
        [FromQuery] int? year,
        [FromQuery] int? month,
        [FromQuery] string? type,
        CancellationToken cancellationToken)
    {
        var result = await cashTransactionService.GetTagSummaryAsync(year, month, type, cancellationToken);
        return result.Status == ApplicationResultStatus.ValidationError
            ? BadRequest(result.ErrorMessage)
            : Ok(result.Value);
    }

    [HttpPost]
    public async Task<ActionResult<CashTransaction>> Create(
        [FromBody] CashTransactionUpsertRequest request,
        CancellationToken cancellationToken)
    {
        var result = await cashTransactionService.CreateAsync(request, cancellationToken);
        return result.Status == ApplicationResultStatus.ValidationError
            ? BadRequest(result.ErrorMessage)
            : Ok(result.Value);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<CashTransaction>> Update(
        int id,
        [FromBody] CashTransactionUpsertRequest request,
        CancellationToken cancellationToken)
    {
        var result = await cashTransactionService.UpdateAsync(id, request, cancellationToken);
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
        var result = await cashTransactionService.DeleteAsync(id, cancellationToken);
        return result.Status == ApplicationResultStatus.NotFound ? NotFound() : NoContent();
    }
}
