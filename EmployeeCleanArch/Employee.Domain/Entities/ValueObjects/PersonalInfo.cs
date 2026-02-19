using System;

namespace Employee.Domain.Entities.ValueObjects
{
  public class PersonalInfo
  {
    public DateTime Dob { get; set; }
    public string Gender { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string IdentityCard { get; set; } = string.Empty;
    public string MaritalStatus { get; set; } = string.Empty;
    public string Nationality { get; set; } = string.Empty;
    public string Hometown { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string PostalCode { get; set; } = string.Empty;
    public int DependentCount { get; set; } = 0;
  }

  public class JobDetails
  {
    public string DepartmentId { get; set; } = string.Empty; // Reference
    public string PositionId { get; set; } = string.Empty;   // Reference
    public string ManagerId { get; set; } = string.Empty;    // Reference
    public string ShiftId { get; set; } = string.Empty;      // Reference to Shift
    public DateTime JoinDate { get; set; }
    public string Status { get; set; } = "Probation";
    public string? ResumeUrl { get; set; }   // Thêm Resume
    public string? ContractUrl { get; set; } // Thêm Contract
    public DateTime? ProbationEndDate { get; set; } // Thêm ngày kết thúc thử việc
  }

  public class BankDetails
  {
    public string BankName { get; set; } = string.Empty;
    public string AccountNumber { get; set; } = string.Empty;
    public string AccountHolder { get; set; } = string.Empty;
    public string InsuranceCode { get; set; } = string.Empty;
    public string TaxCode { get; set; } = string.Empty;
  }
}