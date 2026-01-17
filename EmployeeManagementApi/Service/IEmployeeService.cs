using EmployeeManagementApi.Models;
using EmployeeManagementApi.Helpers;
using ZstdSharp;
namespace EmployeeManagementApi.Services;


public interface IEmployeeService
{
    Task<PagedList<Employee>> GetAsync(EmployeeParameters parameters);
    Task<Employee?> GetAsync(string id);
    Task CreateAsync(Employee employee);
    Task UpdateAsync(string id, Employee updatedEmployee);
    Task RemoveAsync(string id);
}