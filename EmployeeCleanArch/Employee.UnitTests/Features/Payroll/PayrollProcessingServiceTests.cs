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
using System.Linq;
using System;

namespace Employee.UnitTests.Features.Payroll
{
  public class PayrollProcessingServiceTests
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

    public PayrollProcessingServiceTests()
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
    public async Task CalculatePayrollAsync_ShouldUseBatchSettingsFetch_OPT1()
    {
      // Arrange
      var month = "02";
      var year = "2026";

      // Mock Settings (Batch)
      _mockSettingService.Setup(x => x.GetMultipleAsync(It.IsAny<IEnumerable<string>>()))
          .ReturnsAsync(new Dictionary<string, string> {
                    { "BHXH_RATE", "0.08" },
                    { "STANDARD_WORKING_DAYS", "26" }
          });

      // Mock Employees
      var employees = new List<EmployeeEntity> {
                new EmployeeEntity { Id = "emp1", PersonalInfo = new PersonalInfo { DependentCount = 0 } }
            };
      _mockEmployeeRepo.Setup(x => x.GetPagedAsync(It.IsAny<PaginationParams>()))
          .ReturnsAsync(new PagedResult<EmployeeEntity> { Items = employees });

      // Mock Salaries
      _mockContractRepo.Setup(x => x.GetActiveSalaryInfoAsync())
          .ReturnsAsync(new List<ContractSalaryProjection> {
                    new ContractSalaryProjection { EmployeeId = "emp1", BasicSalary = 10000000, Status = "Active" }
          });

      // Mock Dept & Position (prevent NRE)
      _mockDeptRepo.Setup(x => x.GetNamesByIdsAsync(It.IsAny<List<string>>()))
          .ReturnsAsync(new Dictionary<string, string>());
      _mockPositionRepo.Setup(x => x.GetNamesByIdsAsync(It.IsAny<List<string>>()))
          .ReturnsAsync(new Dictionary<string, string>());

      // Mock Payrolls (Batch) - OPT-2
      _mockPayrollRepo.Setup(x => x.GetByMonthsAsync(It.IsAny<IEnumerable<string>>()))
          .ReturnsAsync(new List<PayrollEntity>());

      // Act
      await _service.CalculatePayrollAsync(month, year);

      // Assert
      // OPT-1: Verify GetMultipleAsync called ONCE
      _mockSettingService.Verify(x => x.GetMultipleAsync(It.IsAny<IEnumerable<string>>()), Times.Once);

      // Verify OLD sequential calls are NOT made
      _mockSettingService.Verify(x => x.GetDecimalAsync(It.IsAny<string>(), It.IsAny<decimal>()), Times.Never);
    }

    [Fact]
    public async Task CalculatePayrollAsync_ShouldUseBatchPayrollFetch_OPT2()
    {
      // Arrange
      var month = "02";
      var year = "2026";
      var prevMonthKey = "01-2026";
      var currentMonthKey = "02-2026";

      // Mock Settings
      _mockSettingService.Setup(x => x.GetMultipleAsync(It.IsAny<IEnumerable<string>>()))
          .ReturnsAsync(new Dictionary<string, string>());

      // Mock Employees (2 employees)
      var employees = new List<EmployeeEntity> {
                new EmployeeEntity { Id = "emp1" },
                new EmployeeEntity { Id = "emp2" }
            };
      _mockEmployeeRepo.Setup(x => x.GetPagedAsync(It.IsAny<PaginationParams>()))
          .ReturnsAsync(new PagedResult<EmployeeEntity> { Items = employees });

      // Mock Salaries
      _mockContractRepo.Setup(x => x.GetActiveSalaryInfoAsync())
          .ReturnsAsync(new List<ContractSalaryProjection> {
                    new ContractSalaryProjection { EmployeeId = "emp1", BasicSalary = 1000 },
                    new ContractSalaryProjection { EmployeeId = "emp2", BasicSalary = 1000 }
          });

      // Mock Attendance
      _mockAttendanceRepo.Setup(x => x.GetByMonthAsync(currentMonthKey))
          .ReturnsAsync(new List<AttendanceBucket>());

      // Mock Dept & Position (prevent NRE)
      _mockDeptRepo.Setup(x => x.GetNamesByIdsAsync(It.IsAny<List<string>>()))
          .ReturnsAsync(new Dictionary<string, string>());
      _mockPositionRepo.Setup(x => x.GetNamesByIdsAsync(It.IsAny<List<string>>()))
          .ReturnsAsync(new Dictionary<string, string>());

      // Mock Batch Payroll Fetch
      _mockPayrollRepo.Setup(x => x.GetByMonthsAsync(It.Is<IEnumerable<string>>(m => m.Contains(currentMonthKey) && m.Contains(prevMonthKey))))
          .ReturnsAsync(new List<PayrollEntity>());

      // Act
      await _service.CalculatePayrollAsync(month, year);

      // Assert
      // OPT-2: Verify GetByMonthsAsync called ONCE
      _mockPayrollRepo.Verify(x => x.GetByMonthsAsync(It.IsAny<IEnumerable<string>>()), Times.Once);

      // Verify N+1 calls are NOT made inside the loop
      _mockPayrollRepo.Verify(x => x.GetByEmployeeAndMonthAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }
  }
}
