using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace FlowerShop.Infrastructure.Persistence.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20260604093534_AddOrderCompletionPaymentAdjustmentRequests")]
partial class AddOrderCompletionPaymentAdjustmentRequests;
