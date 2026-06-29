namespace Domain;

public enum UserRole { Manager, Admin }

public class User
{
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
    public UserRole Role { get; set; }
    public int EmployeeId { get; set; }
}
