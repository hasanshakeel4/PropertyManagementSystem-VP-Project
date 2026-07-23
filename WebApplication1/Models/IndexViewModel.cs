namespace WebApplication1.Models;

public class IndexViewModel
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateTime LoginTime { get; set; } = DateTime.Now;
    public int TotalCustomers { get; set; }
    public int TotalProjects { get; set; }
    public int TotalSubProjects { get; set; }

    public int TotalProperties { get; set; }

}