using FlowerShop.Api.Authorization;
using FlowerShop.Api.Contracts;
using FlowerShop.Application.Contracts;
using FlowerShop.Application.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FlowerShop.Api.Controllers;

[ApiController]
[Authorize]
[PermissionAuthorize("greeting-cards")]
[Route("api/greeting-cards")]
public sealed class GreetingCardsController(IGreetingCardService greetingCardService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResponse<GreetingCardResponse>>> GetPage(
        [FromQuery] string? keyword,
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await greetingCardService.GetPageAsync(keyword, status, page, pageSize, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<GreetingCardResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        var result = await greetingCardService.GetByIdAsync(id, cancellationToken);
        if (result.Status == ApplicationResultStatus.NotFound)
        {
            return NotFound();
        }

        return Ok(result.Value);
    }

    [HttpPost]
    public async Task<ActionResult<GreetingCardResponse>> Create(
        [FromBody] GreetingCardUpsertRequest request,
        CancellationToken cancellationToken)
    {
        var result = await greetingCardService.CreateAsync(request, cancellationToken);
        if (result.Status == ApplicationResultStatus.ValidationError)
        {
            return BadRequest(result.ErrorMessage);
        }

        return Ok(result.Value);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<GreetingCardResponse>> Update(
        int id,
        [FromBody] GreetingCardUpsertRequest request,
        CancellationToken cancellationToken)
    {
        var result = await greetingCardService.UpdateAsync(id, request, cancellationToken);
        if (result.Status == ApplicationResultStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Status == ApplicationResultStatus.ValidationError)
        {
            return BadRequest(result.ErrorMessage);
        }

        return Ok(result.Value);
    }

    [HttpPost("{id:int}/image")]
    [RequestSizeLimit(11 * 1024 * 1024)]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<GreetingCardResponse>> UploadImage(
        int id,
        [FromForm] GreetingCardImageUploadRequest request,
        CancellationToken cancellationToken)
    {
        var image = request.Image;
        if (image is null)
        {
            return BadRequest("Vui lòng chọn ảnh thiệp.");
        }

        var file = new UploadedFile(image.FileName, image.Length, image.OpenReadStream);
        var result = await greetingCardService.UploadImageAsync(id, file, cancellationToken);
        if (result.Status == ApplicationResultStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Status == ApplicationResultStatus.ValidationError)
        {
            return BadRequest(result.ErrorMessage);
        }

        return Ok(result.Value);
    }

    [HttpDelete("{id:int}/image")]
    public async Task<ActionResult<GreetingCardResponse>> RemoveImage(int id, CancellationToken cancellationToken)
    {
        var result = await greetingCardService.RemoveImageAsync(id, cancellationToken);
        if (result.Status == ApplicationResultStatus.NotFound)
        {
            return NotFound();
        }

        return Ok(result.Value);
    }

    [HttpPost("{id:int}/activate")]
    public Task<ActionResult<GreetingCardResponse>> Activate(int id, CancellationToken cancellationToken) =>
        SetActiveAsync(id, true, cancellationToken);

    [HttpPost("{id:int}/revoke")]
    public Task<ActionResult<GreetingCardResponse>> Revoke(int id, CancellationToken cancellationToken) =>
        SetActiveAsync(id, false, cancellationToken);

    private async Task<ActionResult<GreetingCardResponse>> SetActiveAsync(
        int id,
        bool active,
        CancellationToken cancellationToken)
    {
        var result = await greetingCardService.SetActiveAsync(id, active, cancellationToken);
        if (result.Status == ApplicationResultStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Status == ApplicationResultStatus.ValidationError)
        {
            return BadRequest(result.ErrorMessage);
        }

        return Ok(result.Value);
    }
}

[ApiController]
[AllowAnonymous]
[Route("api/public/greeting-cards")]
public sealed class PublicGreetingCardsController(IGreetingCardService greetingCardService) : ControllerBase
{
    [HttpGet("{token}")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult<PublicGreetingCardResponse>> Get(
        string token,
        CancellationToken cancellationToken)
    {
        var result = await greetingCardService.GetPublicAsync(token, cancellationToken);
        if (result.Status == ApplicationResultStatus.NotFound)
        {
            return NotFound(new { message = "Thiệp không tồn tại hoặc đã hết hạn." });
        }

        return Ok(result.Value);
    }
}
