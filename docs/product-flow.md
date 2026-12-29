# Product Flow

## Main files

Backend:

- `backend/FlowerShop.Api/Controllers/ProductsController.cs`
- `backend/FlowerShop.Application/Services/ProductService.cs`
- `backend/FlowerShop.Application/Repositories/IProductRepository.cs`
- `backend/FlowerShop.Infrastructure/Repositories/ProductRepository.cs`
- `backend/FlowerShop.Domain/Entities/Product.cs`
- `backend/FlowerShop.Domain/Entities/ProductImage.cs`
- `backend/FlowerShop.Application/Dtos/ProductDtos.cs`
- `backend/FlowerShop.Application/Dtos/ProductResponseDtos.cs`

Frontend:

- `frontend/pages/products.vue`
- `frontend/pages/orders/new.vue`
- `frontend/pages/orders/[id].vue`

## Purpose

Products are catalog entries for flower arrangements or flower shop items. Orders may reference existing products through `ProductId`, or use manual product names with no product link.

## Product data

Product fields:

- `Id`
- `Name`
- `Price`
- `Description`
- `ImageUrl`
- `ThumbnailUrl`
- `IsActive`
- `CreatedAt`
- `UpdatedAt`
- `Images`

Product image fields:

- `Id`
- `ProductId`
- `ImageUrl`
- `ThumbnailUrl`
- `SortOrder`
- `CreatedAt`

## Create product

Frontend route: `/products`

Backend endpoint: `POST /api/products`

Request:

- Multipart form data.
- Product fields from `ProductUpsertRequest`: `name`, `price`, `description`.
- Optional files in field `images`.

Rules:

- Name is required.
- Price must be greater than 0.
- Product starts active.
- Uploaded images are processed by `ImageProcessingService`, converted to WebP, resized to a maximum dimension of 1920 pixels, and saved to `wwwroot/uploads/products`.
- A 300 pixel WebP thumbnail is saved beside the original file using the same GUID stem and `_thumb.webp` suffix.
- The combined multipart request is limited to 50 MB.
- Image rows are appended with increasing `SortOrder`.
- `Product.ImageUrl` and `Product.ThumbnailUrl` are set from the first image URL/thumbnail URL.

## Update product

Backend endpoint: `PUT /api/products/{id}`

Rules:

- Same validation as create.
- Updates name, price, description, and `UpdatedAt`.
- New uploaded images are appended after existing images.
- Existing images remain unless deleted through image delete endpoint.

## Delete product

Backend endpoint: `DELETE /api/products/{id}`

Behavior:

- Soft delete only.
- Sets `IsActive = false`.
- Updates `UpdatedAt`.

The product remains in the database and can still be referenced by historical order items.

## List product

Backend endpoint: `GET /api/products`

Query params:

- `keyword`: filters product name by `Contains`.
- `includeInactive`: defaults to false.

Paged endpoint: `GET /api/products/paged`

Additional query params:

- `page`: defaults to 1.
- `pageSize`: defaults to 12 and is capped by the backend at 100.

Behavior:

- Includes product images.
- Excludes inactive products by default.
- Sorts by `UpdatedAt` descending.
- PostgreSQL indexes cover active/updated list sorting and product-image `ProductId` lookup.
- Frontend product search calls the list API as the user types, using a short debounce instead of waiting for Enter.
- The `/products` management page uses the paged endpoint and Ant Design pagination so it does not load the full catalog at once. Order create/edit forms still use `GET /api/products` for the product picker.
- Product search is case-insensitive.
- The product management page shows Ant Design skeleton cards while loading. Product list cards render only the primary thumbnail with native lazy loading/async decoding, and show an image count instead of rendering every product image in the list.
- Product cards keep the existing desktop layout, but mobile shows 2 products per row with square image-first cards and no description text in the list view so the grid stays compact.

## Get product detail

Backend endpoint: `GET /api/products/{id}`

Behavior:

- Includes images.
- Returns `ProductResponse`.

## Product image rules

- New image URLs are stored as `/uploads/products/<guid>.webp`.
- New thumbnail URLs are stored as `/uploads/products/<guid>_thumb.webp`.
- Legacy image URLs keep their original extension and are not rewritten by thumbnail migration.
- `SortOrder` controls ordering.
- Primary image is first image by `SortOrder`; fallback is legacy `Product.ImageUrl`. Primary thumbnail follows the first image `ThumbnailUrl`; fallback is `Product.ThumbnailUrl`.
- `DbBootstrapper` backfills `ProductImages` from legacy `Products.ImageUrl` when needed.

Delete image endpoint:

- `DELETE /api/products/{id}/images/{imageId}`
- Deletes the database row.
- Recalculates `Product.ImageUrl` from the remaining first image.
- Updates product `UpdatedAt`.
- Does not delete the physical file.

## Order integration

Order forms load active products from `GET /api/products`.

When a product is selected in an order form:

- `productId` is set.
- `productName` is copied from product name.
- `unitPrice` is copied from product price.

Users can also enter manual product names and prices with no `ProductId`.

Order responses use product images:

- `OrderItemResponse.ProductImageUrl` is populated from first product image when `ProductId` exists.
- Order list preview images include product images after explicit order images. Order list thumbnails use `ThumbnailUrl` when available and fall back to `ImageUrl` only for legacy rows that have not been migrated.

## Seed data

If no products exist, `DbSeeder` adds sample products:

- `Bo hoa pastel mix`
- `Lang hoa khai truong`

Both include sample image URLs under `/uploads/products`.
