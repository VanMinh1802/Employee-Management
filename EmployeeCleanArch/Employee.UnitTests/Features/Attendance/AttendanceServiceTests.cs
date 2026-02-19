using Xunit;
using Moq;
using Employee.Application.Features.Attendance.Services;
using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Application.Common.Interfaces.Attendance.IService;
using Employee.Domain.Entities.HumanResource;
using Employee.Domain.Entities.Attendance;
using Employee.Application.Features.Attendance.Logic;
using System.Collections.Generic;
using System.Threading.Tasks;
using System;

namespace Employee.UnitTests.Features.Attendance
{
  public class AttendanceServiceTests
  {
    private readonly Mock<IAttendanceRepository> _mockAttendanceRepo;
    private readonly Mock<IEmployeeRepository> _mockEmployeeRepo;

    private readonly AttendanceService _service;

    public AttendanceServiceTests()
    {
      _mockAttendanceRepo = new Mock<IAttendanceRepository>();
      _mockEmployeeRepo = new Mock<IEmployeeRepository>();

      _service = new AttendanceService(
          _mockAttendanceRepo.Object,
          _mockEmployeeRepo.Object
      );
    }

    [Fact]
    public async Task GetTeamAttendanceSummaryAsync_ShouldUseManagerIdFilter_OPT3()
    {
      // Arrange
      var managerId = "mgr_001";
      var fromDate = new DateTime(2026, 2, 1);
      var toDate = new DateTime(2026, 2, 28);

      // Mock Employees (Direct Manager Filter)
      _mockEmployeeRepo.Setup(x => x.GetByManagerIdAsync(managerId))
          .ReturnsAsync(new List<EmployeeEntity> {
                    new EmployeeEntity { Id = "emp1", FullName = "User 1" },
                    new EmployeeEntity { Id = "emp2", FullName = "User 2" }
          });

      // Mock Attendance
      _mockAttendanceRepo.Setup(x => x.GetByMonthsAsync(It.IsAny<IEnumerable<string>>()))
          .ReturnsAsync(new List<AttendanceBucket>());

      // Act
      await _service.GetTeamAttendanceSummaryAsync(managerId, fromDate, toDate);

      // Assert
      // OPT-3: Verify GetByManagerIdAsync is called
      _mockEmployeeRepo.Verify(x => x.GetByManagerIdAsync(managerId), Times.Once);

      // Verify GetAllAsync is NOT called (No full table scan)
      _mockEmployeeRepo.Verify(x => x.GetAllAsync(), Times.Never);
    }
  }
}
