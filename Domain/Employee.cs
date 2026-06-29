namespace Domain;

public class Employee
{
    public int Id { get; set; }
    public string FirstName { get; set; } = "";
    public string? MiddleName { get; set; }
    public string LastName { get; set; } = "";
    public DateOnly JoinDate { get; set; }
    public DateOnly? SeparationDate { get; set; }
    public int? ManagerId { get; set; }
    public string Department { get; set; } = "";
}
