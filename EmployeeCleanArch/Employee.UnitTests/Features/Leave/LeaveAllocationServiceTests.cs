using Xunit;
using Moq;
using Employee.Application.Features.Leave.Services;
using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Application.Common.Interfaces.Organization.IService;
using Employee.Domain.Entities.Leave;
using Employee.Domain.Entities.HumanResource;
using Employee.Domain.Entities.ValueObjects;
using Employee.Application.Common.Models;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using System;

namespace Employee.UnitTests.Features.Leave
{
  public class LeaveAllocationServiceTests
  {
    private readonly Mock<ILeaveAllocationRepository> _mockAllocationRepo;
    private readonly Mock<ILeaveTypeRepository> _mockLeaveTypeRepo;
    private readonly Mock<IEmployeeRepository> _mockEmployeeRepo;

    private readonly LeaveAllocationService _service;

    public LeaveAllocationServiceTests()
    {
      _mockAllocationRepo = new Mock<ILeaveAllocationRepository>();
      _mockLeaveTypeRepo = new Mock<ILeaveTypeRepository>();
      _mockEmployeeRepo = new Mock<IEmployeeRepository>();

      _service = new LeaveAllocationService(
          _mockAllocationRepo.Object,
          _mockLeaveTypeRepo.Object,
          _mockEmployeeRepo.Object
      );
    }

    [Fact]
    public async Task RunMonthlyAccrualAsync_ShouldProcessAllEmployees_OPT8()
    {
      // Arrange
      // Mock Employees (List > 1000 to verify full fetch, but for unit test just need to verify method call)
      var employees = new List<EmployeeEntity> {
                new EmployeeEntity { Id = "emp1", JobDetails = new JobDetails { Status = "Official" } },
                new EmployeeEntity { Id = "emp2", JobDetails = new JobDetails { Status = "Probation" } }
            };

      // OPT-8 Verification: Expect GetAllAsync call
      _mockEmployeeRepo.Setup(x => x.GetAllAsync())
          .ReturnsAsync(employees);

      // Mock Leave Types
      var accrualType = new LeaveType { Id = "AL", IsAccrual = true, AccrualRatePerMonth = 1.0 };
      _mockLeaveTypeRepo.Setup(x => x.GetPagedAsync(It.IsAny<PaginationParams>()))
          .ReturnsAsync(new PagedResult<LeaveType> { Items = new List<LeaveType> { accrualType } });

      // Mock Existing Allocation (None)
      _mockAllocationRepo.Setup(x => x.GetByEmployeeAndTypeAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
          .ReturnsAsync((LeaveAllocation?)null);

      // Act
      await _service.RunMonthlyAccrualAsync();

      // Assert
      // OPT-8: Verify GetAllAsync() is called
      _mockEmployeeRepo.Verify(x => x.GetAllAsync(), Times.Once);

      // Verify GetPagedAsync with limit is NOT called for employees
      // Note: Verify arguments if necessary. Here ensuring logic flow uses methods returning full list.
      _mockEmployeeRepo.Verify(x => x.GetPagedAsync(It.IsAny<PaginationParams>()), Times.Never);
    }
  }
}
