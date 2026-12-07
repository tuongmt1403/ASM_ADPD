namespace StudentManagement.Models.Entities;

public class Major : BaseEntity
{
    public string Code { get; set; } = string.Empty; // e.g. "SE", "GD", "BM"
    public string Name { get; set; } = string.Empty; // e.g. "Software Engineering"
    public string Description { get; set; } = string.Empty;
    public int TotalCreditsRequired { get; set; } = 120;

    public Major() { }

    public Major(string code, string name, string description, int totalCreditsRequired = 120)
    {
        Code = code;
        Name = name;
        Description = description;
        TotalCreditsRequired = totalCreditsRequired;
    }
}
