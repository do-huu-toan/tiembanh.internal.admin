using FlowerShop.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Infrastructure.Persistence;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext dbContext)
    {
        if (!await dbContext.Users.AnyAsync())
        {
            var admin = new User
            {
                Username = "admin",
                FullName = "Administrator",
                Role = "Admin",
                CreatedAt = DateTime.UtcNow
            };

            var hasher = new PasswordHasher<User>();
            admin.PasswordHash = hasher.HashPassword(admin, "admin123");
            dbContext.Users.Add(admin);
        }

        if (!await dbContext.Products.AnyAsync())
        {
            dbContext.Products.AddRange(
                new Product
                {
                    Name = "Bo hoa pastel mix",
                    Price = 850000m,
                    Description = "Mau pastel nhe, phu hop tang sinh nhat.",
                    ImageUrl = "/uploads/products/sample-product-1.jpg",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                    Images =
                    [
                        new ProductImage
                        {
                            ImageUrl = "/uploads/products/sample-product-1.jpg",
                            SortOrder = 0,
                            CreatedAt = DateTime.UtcNow
                        }
                    ]
                },
                new Product
                {
                    Name = "Lang hoa khai truong",
                    Price = 1200000m,
                    Description = "Lang hoa tone vang do noi bat.",
                    ImageUrl = "/uploads/products/sample-product-2.jpg",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                    Images =
                    [
                        new ProductImage
                        {
                            ImageUrl = "/uploads/products/sample-product-2.jpg",
                            SortOrder = 0,
                            CreatedAt = DateTime.UtcNow
                        }
                    ]
                });
        }

        await dbContext.SaveChangesAsync();
    }
}
