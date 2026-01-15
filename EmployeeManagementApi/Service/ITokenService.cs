using EmployeeManagementApi.Models;//su dung model User

namespace EmployeeManagementApi.Service
{
    public interface ITokenService
    {
        string CreateToken(User user);
    }
}
