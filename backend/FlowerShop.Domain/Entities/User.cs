namespace FlowerShop.Domain.Entities;

public class User
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string? FullName { get; set; }
    public string Role { get; set; } = "Staff";
    public string ScreenPermissions { get; set; } = "dashboard,dashboard-finance,products,orders,cash-transactions,customers,attendance,users";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
}
