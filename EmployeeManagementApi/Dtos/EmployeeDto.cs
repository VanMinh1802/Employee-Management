namespace EmployeeManagementApi.Dtos;

//du lieu tra ve frontend khi truy van nhan vien
public class EmployeeDto
{
    public string Id { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string FullName { get; set; } = null!;
    public string Code { get; set; } = null!;
    public string Department { get; set; } = null!;
    public decimal Salary { get; set; }

    public string? AvatarUrl { get; set; }
}