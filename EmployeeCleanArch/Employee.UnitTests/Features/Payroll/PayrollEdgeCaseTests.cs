using Xunit;
using Moq;
using Employee.Application.Features.Payroll.Services;
using Employee.Application.Common.Interfaces;
using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Application.Common.Interfaces.Organization.IService;
using Employee.Domain.Entities.Payroll;
using Employee.Domain.Entities.HumanResource;
using Employee.Domain.Entities.Attendance;
using Employee.Domain.Entities.ValueObjects;
using Employee.Application.Common.Models;
using System.Collections.Generic;
using System.Threading.Tasks;
using System;

namespace Employee.UnitTests.Features.Payroll
{
    public class PayrollEdgeCaseTests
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

        public PayrollEdgeCaseTests()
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
            
            // Default Dept/Pos mocks
            _mockDeptRepo.Setup(x => x.GetNamesByIdsAsync(It.IsAny<List<string>>())).ReturnsAsync(new Dictionary<string, string>());
            _mockPositionRepo.Setup(x => x.GetNamesByIdsAsync(It.IsAny<List<string>>())).ReturnsAsync(new Dictionary<string, string>());
            
            // Default Settings
            _mockSettingService.Setup(x => x.GetMultipleAsync(It.IsAny<IEnumerable<string>>()))
                .ReturnsAsync(new Dictionary<string, string> {
                    { "BHXH_RATE", "0.08" }, { "BHYT_RATE", "0.015" }, { "BHTN_RATE", "0.01" },
                    { "INSURANCE_SALARY_CAP", "36000000" },
                    { "PERSONAL_DEDUCTION", "11000000" }, { "DEPENDENT_DEDUCTION", "4400000" },
                    { "STANDARD_WORKING_DAYS", "26" }
                });
        }

        [Fact]
        public async Task ShouldSetDebt_WhenNetIsNegative()
        {
            // Scenario: Low Salary (2M), high insurance/deductions (simulated via base salary, 
            // but actually insurance is % of salary, so net won't be negative purely from insurance unless valid rates.
            // Let's simulate negative via Huge Advance Payment? Current logic doesn't support Advance Payment field yet.
            // Or let's simulate Manual Adjustment?
            // Wait, logic says: Net = Gross - Insurance - Tax - DebtPaid.
            // If No DebtPaid, how can Net be negative?
            // Gross = 2M. Insurance ~10.5% = 210k. Tax = 0. Net = 1.79M. Not negative.
            
            // Ah, maybe Unpaid Leave deduction?
            // If ActualWorkingDays is very low?
            // Gross = (Base / Standard) * Actual.
            // If Actual = 0. Gross = 0.
            // But Insurance logic: "Insurance is based on Base Salary".
            // Implementation line 120: insuranceSalary = Math.Min(baseSalary, cap).
            // Line 121: bhxh = insuranceSalary * rate.
            // So even if I work 0 days, I might still have to pay Insurance on full base salary?
            // (Vietnamese law depends, but let's assume system logic does this).
            
            // Case: Base Salary = 10M. Actual Days = 0.
            // Gross = 0.
            // Insurance = 10M * 10.5% = 1.05M.
            // Net = 0 - 1.05M = -1.05M.
            // Expected: Net = 0. Debt = 1.05M.

            var month = "02";
            var year = "2026";
            var empId = "emp1";

            // Mock Employee
            _mockEmployeeRepo.Setup(x => x.GetPagedAsync(It.IsAny<PaginationParams>()))
                .ReturnsAsync(new PagedResult<EmployeeEntity> { Items = new List<EmployeeEntity> { new EmployeeEntity { Id = empId } } });

            // Mock Salary
            _mockContractRepo.Setup(x => x.GetActiveSalaryInfoAsync())
                .ReturnsAsync(new List<ContractSalaryProjection> {
                    new ContractSalaryProjection { EmployeeId = empId, BasicSalary = 10000000, Status = "Active" }
                });

            // Mock Attendance (0 days)
            _mockAttendanceRepo.Setup(x => x.GetByMonthAsync(It.IsAny<string>()))
                .ReturnsAsync(new List<AttendanceBucket> {
                    new AttendanceBucket { EmployeeId = empId, TotalPresent = 0 }
                });

            // Mock Payroll (No prev debt)
            _mockPayrollRepo.Setup(x => x.GetByMonthsAsync(It.IsAny<IEnumerable<string>>()))
                .ReturnsAsync(new List<PayrollEntity>());

            // Act
            await _service.CalculatePayrollAsync(month, year);

            // Assert
            _mockPayrollRepo.Verify(x => x.CreateAsync(It.Is<PayrollEntity>(p => 
                p.EmployeeId == empId &&
                p.FinalNetSalary == 0 &&
                p.DebtAmount > 0 // Should be around 1.05M
            )), Times.Once);
        }

        [Fact]
        public async Task ShouldDeductDebt_WhenPreviousDebtExists()
        {
            // Scenario:
            // Base: 20M. Net (before debt) ~17.46M.
            // Prev Debt: 5M.
            // Expected: Net = 12.46M. DebtPaid = 5M. NewDebt = 0.

            var month = "02";
            var year = "2026";
            var empId = "emp1";
            var prevMonthKey = "01-2026";

            // Mock Employee & Salary (20M)
            _mockEmployeeRepo.Setup(x => x.GetPagedAsync(It.IsAny<PaginationParams>()))
                .ReturnsAsync(new PagedResult<EmployeeEntity> { Items = new List<EmployeeEntity> { new EmployeeEntity { Id = empId, PersonalInfo = new PersonalInfo() } } });
             _mockContractRepo.Setup(x => x.GetActiveSalaryInfoAsync())
                .ReturnsAsync(new List<ContractSalaryProjection> {
                    new ContractSalaryProjection { EmployeeId = empId, BasicSalary = 20000000, Status = "Active" }
                });

            // Mock Attendance (Full)
            _mockAttendanceRepo.Setup(x => x.GetByMonthAsync(It.IsAny<string>()))
                .ReturnsAsync(new List<AttendanceBucket> {
                    new AttendanceBucket { EmployeeId = empId, TotalPresent = 26 }
                });

            // Mock Previous Payroll with Debt
            var prevPayroll = new PayrollEntity { EmployeeId = empId, Month = prevMonthKey, DebtAmount = 5000000 };
            _mockPayrollRepo.Setup(x => x.GetByMonthsAsync(It.IsAny<IEnumerable<string>>()))
                .ReturnsAsync(new List<PayrollEntity> { prevPayroll });

            // Act
            await _service.CalculatePayrollAsync(month, year);

            // Assert
            _mockPayrollRepo.Verify(x => x.CreateAsync(It.Is<PayrollEntity>(p => 
                p.DebtPaid == 5000000 &&
                p.FinalNetSalary < 13000000 && p.FinalNetSalary > 12000000 // approx 12.46M
            )), Times.Once);
        }
    }
}
