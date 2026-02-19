using Employee.Application.Features.HumanResource.Dtos;
using Employee.Domain.Entities.HumanResource;
using Employee.Domain.Entities.ValueObjects;

namespace Employee.Application.Features.HumanResource.Mappers
{
    public static class ContractMapper
    {
        // 1. DTO -> ENTITY (Dùng cho Create)
        public static ContractEntity ToEntity(this CreateContractDto dto)
        {
            return new ContractEntity
            {
                EmployeeId = dto.EmployeeId,
                ContractCode = dto.ContractCode,
                Type = dto.ContractType, // Map từ ContractType
                StartDate = dto.StartDate,
                EndDate = dto.EndDate,
                Status = "Active", // Mặc định khi tạo mới
                CreatedAt = DateTime.UtcNow,

                // Map Nested SalaryDto -> SalaryComponents (Value Object)
                Salary = new SalaryComponents
                {
                    BasicSalary = dto.Salary.BasicSalary,
                    TransportAllowance = dto.Salary.TransportAllowance,
                    LunchAllowance = dto.Salary.LunchAllowance,
                    OtherAllowance = dto.Salary.OtherAllowance
                }
            };
        }

        // 2. ENTITY -> DTO (Dùng cho View/Get)
        public static ContractDto ToDto(this ContractEntity entity)
        {
            // Tính tổng lương (Gross) để FE đỡ phải cộng
            var totalSalary = entity.Salary.BasicSalary
                            + entity.Salary.TransportAllowance
                            + entity.Salary.LunchAllowance
                            + entity.Salary.OtherAllowance;

            return new ContractDto
            {
                Id = entity.Id,
                EmployeeId = entity.EmployeeId,
                // EmployeeName sẽ được Service điền vào sau (vì ContractEntity k chứa tên NV)
                ContractCode = entity.ContractCode,
                ContractType = entity.Type,
                StartDate = entity.StartDate,
                EndDate = entity.EndDate,
                Status = entity.Status,

                Salary = new SalaryInfoDto
                {
                    BasicSalary = entity.Salary.BasicSalary,
                    TotalSalary = totalSalary // Field tính toán
                }
            };
        }

        // 3. UPDATE ENTITY (Dùng cho Update)
        // Helper để update các trường cho phép từ DTO vào Entity có sẵn
        public static void UpdateFromDto(this ContractEntity entity, UpdateContractDto dto)
        {
            if (dto.EndDate.HasValue) entity.EndDate = dto.EndDate;
            if (dto.Status != null) entity.Status = dto.Status;

            if (dto.Salary != null)
            {
                entity.Salary = new SalaryComponents
                {
                    BasicSalary = dto.Salary.BasicSalary,
                    TransportAllowance = dto.Salary.TransportAllowance,
                    LunchAllowance = dto.Salary.LunchAllowance,
                    OtherAllowance = dto.Salary.OtherAllowance
                };
            }
        }
    }
}