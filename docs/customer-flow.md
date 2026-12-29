# Customer Flow

## Main files

Backend:

- `backend/FlowerShop.Api/Controllers/CustomersController.cs`
- `backend/FlowerShop.Application/Services/CustomerService.cs`
- `backend/FlowerShop.Application/Repositories/ICustomerRepository.cs`
- `backend/FlowerShop.Infrastructure/Repositories/CustomerRepository.cs`
- `backend/FlowerShop.Domain/Entities/Customer.cs`
- `backend/FlowerShop.Application/Dtos/CustomerDtos.cs`
- `backend/FlowerShop.Api/Controllers/OrdersController.cs`

Frontend:

- `frontend/pages/customers.vue`
- `frontend/pages/orders/new.vue`
- `frontend/pages/orders/[id].vue`

## Purpose

Customers are stored for quick lookup during order creation and for maintaining name, phone, and address history keyed by phone number.

## Customer data

Fields:

- `Id`
- `FullName`
- `Phone`
- `Address`
- `CreatedAt`
- `UpdatedAt`

Database rules:

- `Phone` has a unique index.

## Customer list/search

Backend endpoint: `GET /api/customers`

Query params:

- `keyword`

Search matches:

- Phone contains keyword.
- Full name contains keyword.
- Address contains keyword.

Behavior:

- Sorts by `UpdatedAt` descending.
- Takes 30 results.

Frontend customer page uses this for search and display.

Order create page uses this for phone autocomplete:

- Search starts when typed keyword length is at least 3.
- Selecting a customer fills name, phone, and address.

## Create customer

Backend endpoint: `POST /api/customers`

Rules:

- Full name is required.
- Phone is required.
- Full name, phone, and address are trimmed.
- Created and updated timestamps use `DateTime.UtcNow`.

## Update customer

Backend endpoint: `PUT /api/customers/{id}`

Rules:

- Customer must exist.
- Full name, phone, and address are overwritten from request.
- `UpdatedAt` is refreshed.

Current backend update does not explicitly validate blank full name/phone on update, so callers should keep UI validation strict when extending this area.

## Order customer upsert

Order create and update call `UpsertCustomerAsync`.

Behavior:

- Uses trimmed phone as identity.
- If the phone does not exist, creates a new customer with order customer name/address.
- If the phone exists, updates full name, address, and `UpdatedAt`.

This means order entry is also a customer data maintenance path.

## Phone validation

Order validation requires Vietnamese phone format:

```text
^(0|\+84)[0-9]{9,10}$
```

Customer create endpoint only requires phone to be non-empty. The stricter phone regex currently lives in order validation.
