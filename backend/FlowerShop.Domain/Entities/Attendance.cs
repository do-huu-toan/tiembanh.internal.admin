namespace FlowerShop.Domain.Entities;

public class Attendance
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public DateTime WorkDate { get; set; }
    public TimeSpan ArrivedAt { get; set; }
    public TimeSpan LeftAt { get; set; }
    public int WorkedMinutes { get; set; }
    public string? Note { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public User? Employee { get; set; }
}
