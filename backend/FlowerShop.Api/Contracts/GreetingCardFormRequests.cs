using Microsoft.AspNetCore.Http;

namespace FlowerShop.Api.Contracts;

public sealed class GreetingCardImageUploadRequest
{
    public IFormFile? Image { get; set; }
}
