using Xunit;
using Moq;
using Employee.Application.Features.Payroll.Services;
using Employee.Application.Common.Interfaces;
using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Application.Common.Interfaces.Organization.IService;
using Employee.Domain.Entities.Payroll;
using Employee.Domain.Entities.HumanResource;
using Employee.Domain.Entities.Attendance;
using Employee.Domain.Entities.ValueObjects; // Important for PersonalInfo/JobDetails
using Employee.Application.Common.Models;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using System;

namespace Employee.UnitTests.Features.Payroll
{
    public class PayrollCalculationTests
    {
        private readonly Mock<IPayrollRepository> _mockPayrollRepo;
        private readonly Mock<IEmployeeRepository> _mockEmployeeRepo;
        private readonly Mock<IContractRepository> _mockContractRepo;
        private readonly Mock<IAttendanceRepository> _mockAttendanceRepo;
        private readonly Mock<ILeaveAllocationRepository> _mockLeaveRepo;
        private readonly Mock<IDepartmentRepository> _mockDeptRepo;
        private readonly Mock<IPositionRepository> _mockPositionRepo;
        private readonly Mock<IUnitOfWork> _mockUnitOfWork;
        private readonly Mock<ISystemSettingService> _mockSettingService;

        private readonly PayrollProcessingService _service;

        public PayrollCalculationTests()
        {
            _mockPayrollRepo = new Mock<IPayrollRepository>();
            _mockEmployeeRepo = new Mock<IEmployeeRepository>();
            _mockContractRepo = new Mock<IContractRepository>();
            _mockAttendanceRepo = new Mock<IAttendanceRepository>();
            _mockLeaveRepo = new Mock<ILeaveAllocationRepository>();
            _mockDeptRepo = new Mock<IDepartmentRepository>();
            _mockPositionRepo = new Mock<IPositionRepository>();
            _mockUnitOfWork = new Mock<IUnitOfWork>();
            _mockSettingService = new Mock<ISystemSettingService>();

            _service = new PayrollProcessingService(
                _mockPayrollRepo.Object,
                _mockEmployeeRepo.Object,
                _mockContractRepo.Object,
                _mockAttendanceRepo.Object,
                _mockLeaveRepo.Object,
                _mockDeptRepo.Object,
                _mockPositionRepo.Object,
                _mockUnitOfWork.Object,
                _mockSettingService.Object
            );
        }

        [Fact]
        public async Task CalculatePayrollAsync_ShouldCalculateCorrectNetSalary_For20M_Gross()
        {
            // Scenario:
            // Base Salary: 20,000,000
            // Standard Days: 26
            // Actual Days: 26
            // Allowances: 0
            // Dependents: 0
            // Expected:
            // - Insurance Base: 20M (Cap is 36M so full base)
            // - BHXH (8%): 1,600,000
            // - BHYT (1.5%): 300,000
            // - BHTN (1%): 200,000
            // - Total Insurance: 2,100,000
            // - Income Before Tax: 17,900,000
            // - Personal Deduction: 11,000,000
            // - Taxable Income: 6,900,000
            // - Tax (Level 2): 6.9M * 10% - 250,000 = 440,000
            // - Net Salary: 17,900,000 - 440,000 = 17,460,000

            var month = "02";
            var year = "2026";
            var monthKey = "02-2026";

            // 1. Mock Settings
            _mockSettingService.Setup(x => x.GetMultipleAsync(It.IsAny<IEnumerable<string>>()))
                .ReturnsAsync(new Dictionary<string, string> {
                    { "BHXH_RATE", "0.08" },
                    { "BHYT_RATE", "0.015" },
                    { "BHTN_RATE", "0.01" },
                    { "INSURANCE_SALARY_CAP", "36000000" },
                    { "PERSONAL_DEDUCTION", "11000000" },
                    { "DEPENDENT_DEDUCTION", "4400000" },
                    { "STANDARD_WORKING_DAYS", "26" }
                });

            // 2. Mock Employee
            var employeeId = "emp_20m";
            var employees = new List<EmployeeEntity> {
                new EmployeeEntity { 
                    Id = employeeId, 
                    FullName = "Rich Employee",
                    PersonalInfo = new PersonalInfo { DependentCount = 0 },
                    JobDetails = new JobDetails { DepartmentId = "d1", PositionId = "p1" }
                }
            };
            _mockEmployeeRepo.Setup(x => x.GetPagedAsync(It.IsAny<PaginationParams>()))
                .ReturnsAsync(new PagedResult<EmployeeEntity> { Items = employees });

            // 3. Mock Salary
            _mockContractRepo.Setup(x => x.GetActiveSalaryInfoAsync())
                .ReturnsAsync(new List<ContractSalaryProjection> {
                    new ContractSalaryProjection { EmployeeId = employeeId, BasicSalary = 20000000, Status = "Active" }
                });

            // 4. Mock Attendance (Full month)
            _mockAttendanceRepo.Setup(x => x.GetByMonthAsync(monthKey))
                .ReturnsAsync(new List<AttendanceBucket> {
                    new AttendanceBucket { EmployeeId = employeeId, TotalPresent = 26, Month = monthKey }
                });

            // 5. Mock Previous Payroll (No Debt)
            _mockPayrollRepo.Setup(x => x.GetByMonthsAsync(It.IsAny<IEnumerable<string>>()))
                .ReturnsAsync(new List<PayrollEntity>());

            // 6. Mock Dept/Pos Names (Avoid NRE)
            _mockDeptRepo.Setup(x => x.GetNamesByIdsAsync(It.IsAny<List<string>>()))
                .ReturnsAsync(new Dictionary<string, string>());
            _mockPositionRepo.Setup(x => x.GetNamesByIdsAsync(It.IsAny<List<string>>()))
                .ReturnsAsync(new Dictionary<string, string>());

            // Act
            await _service.CalculatePayrollAsync(month, year);

            // Assert
            _mockPayrollRepo.Verify(x => x.CreateAsync(It.Is<PayrollEntity>(p => 
                p.EmployeeId == employeeId &&
                p.GrossIncome == 20000000 &&
                p.SocialInsurance == 1600000 && // 8%
                p.HealthInsurance == 300000 && // 1.5%
                p.UnemploymentInsurance == 200000 && // 1%
                p.PersonalIncomeTax == 440000 && // Tax Level 2
                p.FinalNetSalary == 17460000 // Net
            )), Times.Once);
        }
    }
}
