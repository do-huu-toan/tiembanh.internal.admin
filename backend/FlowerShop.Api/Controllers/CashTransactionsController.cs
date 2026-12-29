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
        CancellationToken cancellationToken)
    {
        return Ok(await cashTransactionService.GetAllAsync(
            fromDate,
            toDate,
            type,
            cancellationToken));
    }

    [HttpGet("paged")]
    public async Task<ActionResult<PagedResponse<CashTransaction>>> GetPage(
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] string? type,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        return Ok(await cashTransactionService.GetPageAsync(
            fromDate,
            toDate,
            type,
            page,
            pageSize,
            cancellationToken));
    }

    [HttpPost]
    public async Task<ActionResult<CashTransaction>> Create(
        [FromBody] CashTransactionUpsertRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await cashTransactionService.CreateAsync(request, cancellationToken));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<CashTransaction>> Update(
        int id,
        [FromBody] CashTransactionUpsertRequest request,
        CancellationToken cancellationToken)
    {
        var result = await cashTransactionService.UpdateAsync(id, request, cancellationToken);
        return result.Status == ApplicationResultStatus.NotFound
            ? NotFound()
            : Ok(result.Value);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var result = await cashTransactionService.DeleteAsync(id, cancellationToken);
        return result.Status == ApplicationResultStatus.NotFound ? NotFound() : NoContent();
    }
}
