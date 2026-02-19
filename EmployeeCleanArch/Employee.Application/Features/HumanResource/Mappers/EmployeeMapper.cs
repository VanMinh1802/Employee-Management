using Employee.Application.Features.HumanResource.Dtos;
using Employee.Domain.Entities.HumanResource;
using Employee.Domain.Entities.ValueObjects;

namespace Employee.Application.Features.HumanResource.Mappers
{
  public static class EmployeeMapper
  {
    // 1. DTO -> ENTITY (Create)
    public static EmployeeEntity ToEntity(this CreateEmployeeDto dto)
    {
      return new EmployeeEntity
      {
        EmployeeCode = dto.EmployeeCode,
        FullName = dto.FullName,
        Email = dto.Email,
        AvatarUrl = dto.AvatarUrl,
        CreatedAt = DateTime.UtcNow,

        // Map cụm PersonalInfo
        PersonalInfo = new PersonalInfo
        {
          Dob = dto.PersonalInfo.DateOfBirth,
          Gender = dto.PersonalInfo.Gender,
          Phone = dto.PersonalInfo.PhoneNumber,
          Address = dto.PersonalInfo.Address,
          IdentityCard = dto.PersonalInfo.IdentityCard,
          MaritalStatus = dto.PersonalInfo.MaritalStatus,
          Nationality = dto.PersonalInfo.Nationality,
          Hometown = dto.PersonalInfo.Hometown,
          Country = dto.PersonalInfo.Country,
          City = dto.PersonalInfo.City,
          PostalCode = dto.PersonalInfo.PostalCode
        },

        // Map cụm JobDetails
        JobDetails = new JobDetails
        {
          DepartmentId = dto.JobDetails.DepartmentId,
          PositionId = dto.JobDetails.PositionId,
          JoinDate = dto.JobDetails.JoinDate,
          Status = dto.JobDetails.Status,
          ShiftId = dto.JobDetails.ShiftId ?? string.Empty,
          ResumeUrl = dto.JobDetails.ResumeUrl,
          ContractUrl = dto.JobDetails.ContractUrl,
          ManagerId = dto.JobDetails.ManagerId ?? string.Empty,  // Map ManagerId
          ProbationEndDate = dto.JobDetails.ProbationEndDate // Map ProbationEndDate
        },

        // Map cụm BankDetails
        BankDetails = new BankDetails
        {
          BankName = dto.BankDetails.BankName,
          AccountNumber = dto.BankDetails.AccountNumber,
          AccountHolder = dto.BankDetails.AccountHolder ?? dto.FullName, // Nếu không nhập chủ TK thì lấy tên NV
          InsuranceCode = dto.BankDetails.InsuranceCode,
          TaxCode = dto.BankDetails.TaxCode
        }
      };
    }

    // 2. ENTITY -> DTO (View)
    public static EmployeeDto ToDto(this EmployeeEntity entity)
    {
      return new EmployeeDto
      {
        Id = entity.Id,
        EmployeeCode = entity.EmployeeCode,
        FullName = entity.FullName,
        Email = entity.Email,
        AvatarUrl = entity.AvatarUrl,
        Version = entity.Version,

        PersonalInfo = new PersonalInfoDto
        {
          DateOfBirth = entity.PersonalInfo.Dob,
          Gender = entity.PersonalInfo.Gender,
          PhoneNumber = entity.PersonalInfo.Phone,
          Address = entity.PersonalInfo.Address,
          IdentityCard = entity.PersonalInfo.IdentityCard,
          MaritalStatus = entity.PersonalInfo.MaritalStatus,
          Nationality = entity.PersonalInfo.Nationality,
          Hometown = entity.PersonalInfo.Hometown,
          Country = entity.PersonalInfo.Country,
          City = entity.PersonalInfo.City,
          PostalCode = entity.PersonalInfo.PostalCode
        },

        JobDetails = new JobDetailsDto
        {
          DepartmentId = entity.JobDetails.DepartmentId,
          PositionId = entity.JobDetails.PositionId,
          JoinDate = entity.JobDetails.JoinDate,
          Status = entity.JobDetails.Status,
          ShiftId = entity.JobDetails.ShiftId,
          ResumeUrl = entity.JobDetails.ResumeUrl,
          ContractUrl = entity.JobDetails.ContractUrl,
          ManagerId = entity.JobDetails.ManagerId,
          ProbationEndDate = entity.JobDetails.ProbationEndDate
          // DepartmentName & PositionName sẽ do Service map thêm vào
        },

        BankDetails = new BankDetailsDto
        {
          BankName = entity.BankDetails.BankName,
          AccountNumber = entity.BankDetails.AccountNumber,
          AccountHolder = entity.BankDetails.AccountHolder,
          InsuranceCode = entity.BankDetails.InsuranceCode,
          TaxCode = entity.BankDetails.TaxCode
        }
      };
    }

    // 3. UPDATE ENTITY
    // Hàm này cực kỳ hữu ích cho UpdateHandlers
    public static void UpdateFromDto(this EmployeeEntity entity, UpdateEmployeeDto dto)
    {
      // Các trường cơ bản
      entity.FullName = dto.FullName;
      entity.Email = dto.Email;
      if (dto.AvatarUrl != null) entity.AvatarUrl = dto.AvatarUrl;

      // Update PersonalInfo (Tạo object mới vì Value Object trong DDD nên là Immutable - Bất biến)
      entity.PersonalInfo = new PersonalInfo
      {
        Dob = dto.PersonalInfo.DateOfBirth,
        Gender = dto.PersonalInfo.Gender,
        Phone = dto.PersonalInfo.PhoneNumber,
        Address = dto.PersonalInfo.Address,
        IdentityCard = dto.PersonalInfo.IdentityCard,
        MaritalStatus = dto.PersonalInfo.MaritalStatus,
        Nationality = dto.PersonalInfo.Nationality,
        Hometown = dto.PersonalInfo.Hometown,
        Country = dto.PersonalInfo.Country,
        City = dto.PersonalInfo.City,
        PostalCode = dto.PersonalInfo.PostalCode
      };

      // Update JobDetails
      entity.JobDetails = new JobDetails
      {
        DepartmentId = dto.JobDetails.DepartmentId,
        PositionId = dto.JobDetails.PositionId,
        JoinDate = dto.JobDetails.JoinDate,
        Status = dto.JobDetails.Status,
        ShiftId = dto.JobDetails.ShiftId ?? string.Empty,
        ResumeUrl = dto.JobDetails.ResumeUrl,
        ContractUrl = dto.JobDetails.ContractUrl,
        ManagerId = dto.JobDetails.ManagerId ?? string.Empty,
        ProbationEndDate = dto.JobDetails.ProbationEndDate
      };

      // Update BankDetails
      entity.BankDetails = new BankDetails
      {
        BankName = dto.BankDetails.BankName,
        AccountNumber = dto.BankDetails.AccountNumber,
        AccountHolder = dto.BankDetails.AccountHolder ?? dto.FullName,
        InsuranceCode = dto.BankDetails.InsuranceCode,
        TaxCode = dto.BankDetails.TaxCode
      };
    }
  }
}