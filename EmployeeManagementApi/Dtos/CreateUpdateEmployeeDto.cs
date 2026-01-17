namespace EmployeeManagementApi.Dtos;

//Du lieu frontend gui len de tao hoac cap nhat nhan vien
public class CreateUpdateEmployeeDto
{
    public string Name { get; set; } = null!;
    public string FullName { get; set; } = null!;
    public string Code { get; set; } = null!;
    public string Department { get; set; } = null!;
    public decimal Salary { get; set; }
    public string? AvatarUrl { get; set; }
}