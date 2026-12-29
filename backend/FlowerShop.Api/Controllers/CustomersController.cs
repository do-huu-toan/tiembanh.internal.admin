using FlowerShop.Application.Contracts;
using FlowerShop.Application.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FlowerShop.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class CustomersController(ICustomerService customerService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<CustomerResponse>>> GetAll(
        [FromQuery] string? keyword,
        CancellationToken cancellationToken)
    {
        return Ok(await customerService.GetAllAsync(keyword, cancellationToken));
    }

    [HttpPost]
    public async Task<ActionResult<CustomerResponse>> Create(
        [FromBody] CustomerUpsertRequest request,
        CancellationToken cancellationToken)
    {
        return ToActionResult(await customerService.CreateAsync(request, cancellationToken));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<CustomerResponse>> Update(
        int id,
        [FromBody] CustomerUpsertRequest request,
        CancellationToken cancellationToken)
    {
        return ToActionResult(await customerService.UpdateAsync(id, request, cancellationToken));
    }

    private ActionResult<CustomerResponse> ToActionResult(
        ApplicationResult<CustomerResponse> result)
    {
        return result.Status switch
        {
            ApplicationResultStatus.NotFound => NotFound(),
            ApplicationResultStatus.ValidationError => BadRequest(result.ErrorMessage),
            _ => Ok(result.Value)
        };
    }
}
