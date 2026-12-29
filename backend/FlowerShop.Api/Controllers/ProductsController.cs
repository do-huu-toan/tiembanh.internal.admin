using FlowerShop.Application.Contracts;
using FlowerShop.Application.Dtos;
using FlowerShop.Api.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FlowerShop.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class ProductsController(
    IProductService productService,
    IInventoryService inventoryService,
    ILogger<ProductsController> logger) : ControllerBase
{
    [HttpGet("{id:int}/materials")]
    public async Task<ActionResult<IReadOnlyList<ProductMaterialResponse>>> GetMaterials(
        int id,
        CancellationToken cancellationToken)
    {
        var result = await inventoryService.GetRecipeAsync(id, cancellationToken);
        return result.Status == ApplicationResultStatus.NotFound ? NotFound() : Ok(result.Value);
    }

    [HttpPut("{id:int}/materials")]
    [PermissionAuthorize("materials-manage")]
    public async Task<ActionResult<IReadOnlyList<ProductMaterialResponse>>> SetMaterials(
        int id,
        [FromBody] List<ProductMaterialRequest> request,
        CancellationToken cancellationToken)
    {
        var result = await inventoryService.SetRecipeAsync(id, request, cancellationToken);
        return result.Status switch
        {
            ApplicationResultStatus.NotFound => NotFound(),
            ApplicationResultStatus.ValidationError => BadRequest(result.ErrorMessage),
            _ => Ok(result.Value)
        };
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ProductResponse>>> GetAll(
        [FromQuery] string? keyword,
        [FromQuery] bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformation(
            "Loading products Keyword={Keyword} IncludeInactive={IncludeInactive}",
            keyword,
            includeInactive);
        var products = await productService.GetAllAsync(
            keyword,
            includeInactive,
            cancellationToken);
        logger.LogInformation("Loaded products Count={ProductCount}", products.Count);
        return Ok(products);
    }

    [HttpGet("paged")]
    public async Task<ActionResult<PagedResponse<ProductResponse>>> GetPage(
        [FromQuery] string? keyword,
        [FromQuery] bool includeInactive = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 12,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformation(
            "Loading products page Keyword={Keyword} IncludeInactive={IncludeInactive} Page={Page} PageSize={PageSize}",
            keyword,
            includeInactive,
            page,
            pageSize);
        var products = await productService.GetPageAsync(
            keyword,
            includeInactive,
            page,
            pageSize,
            cancellationToken);
        logger.LogInformation(
            "Loaded products page Count={ProductCount} Total={Total}",
            products.Items.Count,
            products.Total);
        return Ok(products);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProductResponse>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        logger.LogInformation("Loading product detail ProductId={ProductId}", id);
        var result = await productService.GetByIdAsync(id, cancellationToken);
        if (result.Status == ApplicationResultStatus.NotFound)
        {
            logger.LogWarning("Product detail not found ProductId={ProductId}", id);
            return NotFound();
        }

        return Ok(result.Value);
    }

    [HttpPost]
    public async Task<ActionResult<ProductResponse>> Create(
        [FromForm] ProductUpsertRequest request,
        [FromForm] List<IFormFile>? images,
        CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Creating product Name={ProductName} Price={Price} UploadedImageCount={UploadedImageCount}",
            request.Name,
            request.Price,
            images?.Count ?? 0);

        var result = await productService.CreateAsync(
            request,
            MapFiles(images),
            cancellationToken);
        if (result.Status == ApplicationResultStatus.ValidationError)
        {
            return BadRequest(result.ErrorMessage);
        }

        var product = result.Value!;
        logger.LogInformation(
            "Attached product images ProductId={ProductId} UploadedCount={UploadedCount} TotalImageCount={TotalImageCount}",
            product.Id,
            images?.Count(x => x.Length > 0) ?? 0,
            product.Images.Count);
        logger.LogInformation(
            "Created product ProductId={ProductId} Name={ProductName} ImageCount={ImageCount}",
            product.Id,
            product.Name,
            product.Images.Count);
        return CreatedAtAction(nameof(GetById), new { id = product.Id }, product);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ProductResponse>> Update(
        int id,
        [FromForm] ProductUpsertRequest request,
        [FromForm] List<IFormFile>? images,
        CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Updating product ProductId={ProductId} Name={ProductName} Price={Price} UploadedImageCount={UploadedImageCount}",
            id,
            request.Name,
            request.Price,
            images?.Count ?? 0);

        var result = await productService.UpdateAsync(
            id,
            request,
            MapFiles(images),
            cancellationToken);
        if (result.Status == ApplicationResultStatus.NotFound)
        {
            return NotFound();
        }

        if (result.Status == ApplicationResultStatus.ValidationError)
        {
            return BadRequest(result.ErrorMessage);
        }

        var product = result.Value!;
        if (images is { Count: > 0 })
        {
            logger.LogInformation(
                "Attached product images ProductId={ProductId} UploadedCount={UploadedCount} TotalImageCount={TotalImageCount}",
                product.Id,
                images.Count(x => x.Length > 0),
                product.Images.Count);
        }

        logger.LogInformation(
            "Updated product ProductId={ProductId} Name={ProductName} ImageCount={ImageCount}",
            product.Id,
            product.Name,
            product.Images.Count);
        return Ok(product);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        logger.LogInformation("Soft deleting product ProductId={ProductId}", id);
        var result = await productService.DeleteAsync(id, cancellationToken);
        if (result.Status == ApplicationResultStatus.NotFound)
        {
            return NotFound();
        }

        logger.LogInformation(
            "Soft deleted product ProductId={ProductId} Name={ProductName}",
            id,
            result.Value!.Name);
        return NoContent();
    }

    [HttpDelete("{id:int}/images/{imageId:int}")]
    public async Task<IActionResult> DeleteImage(
        int id,
        int imageId,
        CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Deleting product image ProductId={ProductId} ImageId={ImageId}",
            id,
            imageId);
        var result = await productService.DeleteImageAsync(id, imageId, cancellationToken);
        if (result.Status == ApplicationResultStatus.NotFound)
        {
            return NotFound();
        }

        logger.LogInformation(
            "Deleted product image ProductId={ProductId} ImageId={ImageId} ImageUrl={ImageUrl}",
            id,
            imageId,
            result.Value);
        return NoContent();
    }

    private static IReadOnlyList<UploadedFile> MapFiles(IEnumerable<IFormFile>? files)
    {
        return files?
            .Select(file => new UploadedFile(
                file.FileName,
                file.Length,
                file.OpenReadStream))
            .ToList() ?? [];
    }
}
