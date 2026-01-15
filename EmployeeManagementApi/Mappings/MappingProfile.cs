using AutoMapper;
using EmployeeManagementApi.Models;
using EmployeeManagementApi.Dtos;

namespace EmployeeManagementApi.Mappings;

public class MappingProfile : Profile
{
       public MappingProfile()
    {
        //map tu Employee sang EmployeeDto va nguoc lai
        CreateMap<Employee, EmployeeDto>();
        CreateMap<CreateUpdateEmployeeDto, Employee>();
    }
}