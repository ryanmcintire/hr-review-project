namespace Domain;

public class SurveyRecord
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public int Period { get; set; }
    public int Rating { get; set; }
    public bool Voided { get; set; }
}
