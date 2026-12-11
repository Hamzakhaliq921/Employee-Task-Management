namespace LoginSystem.Models;

public class EmployeeReportRow
{
    public string Username { get; set; } = "";
    public int Total { get; set; }
    public int Completed { get; set; }
    public int Pending => Total - Completed;
    public int Percent => Total == 0 ? 0 : Completed * 100 / Total;
}