using System.Security.Claims;
using FlowerShop.Application.Contracts;
using FlowerShop.Application.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FlowerShop.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class UsersController(IUserService userService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<UserResponse>>> GetAll(
        CancellationToken cancellationToken)
    {
        return Ok(await userService.GetAllAsync(cancellationToken));
    }

    [HttpPost]
    public async Task<ActionResult<UserResponse>> Create(
        [FromBody] UserCreateRequest request,
        CancellationToken cancellationToken)
    {
        if (!CanManageUsers())
        {
            return Forbid();
        }

        return ToActionResult(await userService.CreateAsync(request, cancellationToken));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<UserResponse>> Update(
        int id,
        [FromBody] UserUpdateRequest request,
        CancellationToken cancellationToken)
    {
        if (!CanManageUsers())
        {
            return Forbid();
        }

        return ToActionResult(await userService.UpdateAsync(id, request, cancellationToken));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        if (!HasPermission("users-delete"))
        {
            return Forbid();
        }

        var result = await userService.DeleteAsync(
            id,
            User.FindFirstValue(ClaimTypes.Name),
            cancellationToken);

        return result.Status switch
        {
            ApplicationResultStatus.NotFound => NotFound(),
            ApplicationResultStatus.ValidationError => BadRequest(result.ErrorMessage),
            _ => NoContent()
        };
    }

    private ActionResult<UserResponse> ToActionResult(ApplicationResult<UserResponse> result)
    {
        return result.Status switch
        {
            ApplicationResultStatus.NotFound => NotFound(),
            ApplicationResultStatus.ValidationError => BadRequest(result.ErrorMessage),
            _ => Ok(result.Value)
        };
    }

    private bool CanManageUsers()
    {
        return HasPermission("users");
    }

    private bool HasPermission(string permission)
    {
        if (User.IsInRole("Admin"))
        {
            return true;
        }

        var permissions = User.FindFirstValue("permissions") ?? string.Empty;
        return permissions
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Contains(permission, StringComparer.OrdinalIgnoreCase);
    }
}
