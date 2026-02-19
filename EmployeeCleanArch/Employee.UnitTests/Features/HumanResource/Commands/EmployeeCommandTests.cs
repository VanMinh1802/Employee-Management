using Xunit;
using Moq;
using Employee.Application.Features.HumanResource.Commands.CreateEmployee;
using Employee.Application.Features.HumanResource.Commands.UpdateEmployee;
using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Application.Common.Interfaces.Organization.IService;
using Employee.Application.Common.Interfaces;
using Employee.Domain.Entities.HumanResource;
using Employee.Application.Features.Organization.Dtos;
using Employee.Application.Features.HumanResource.Events;
using Employee.Application.Common.Exceptions;
using MediatR;
using System.Threading;
using System.Threading.Tasks;
using System;
using Employee.Domain.Entities.ValueObjects;
using Employee.Application.Features.HumanResource.Dtos;

namespace Employee.UnitTests.Features.HumanResource.Commands
{
  public class EmployeeCommandTests
  {
    private readonly Mock<IEmployeeRepository> _mockRepo;
    private readonly Mock<IDepartmentService> _mockDeptService;
    private readonly Mock<IPositionService> _mockPosService;
    private readonly Mock<IPublisher> _mockPublisher;
    private readonly Mock<IUnitOfWork> _mockUnitOfWork;

    private readonly CreateEmployeeHandler _createHandler;
    private readonly UpdateEmployeeHandler _updateHandler;

    public EmployeeCommandTests()
    {
      _mockRepo = new Mock<IEmployeeRepository>();
      _mockDeptService = new Mock<IDepartmentService>();
      _mockPosService = new Mock<IPositionService>();
      _mockPublisher = new Mock<IPublisher>();
      _mockUnitOfWork = new Mock<IUnitOfWork>();

      _createHandler = new CreateEmployeeHandler(
          _mockRepo.Object, _mockDeptService.Object, _mockPosService.Object,
          _mockPublisher.Object, _mockUnitOfWork.Object);

      _updateHandler = new UpdateEmployeeHandler(
          _mockRepo.Object, _mockDeptService.Object, _mockPosService.Object,
          _mockPublisher.Object);
    }

    // --- Create Employee Tests ---

    [Fact]
    public async Task Create_Valid_ShouldCreateAndPublishEvent()
    {
      // Arrange
      var command = new CreateEmployeeCommand
      {
        EmployeeCode = "E001",
        FullName = "Test User",
        Email = "test@example.com",
        PersonalInfo = new PersonalInfoDto
        {
          DateOfBirth = DateTime.UtcNow.AddYears(-20),
          IdentityCard = "123456789",
          PhoneNumber = "0901234567",
          Gender = "Male"
        },
        JobDetails = new JobDetailsDto
        {
          DepartmentId = "D1",
          PositionId = "P1",
          JoinDate = DateTime.UtcNow
        },
        BankDetails = new BankDetailsDto
        {
          BankName = "Test Bank",
          AccountNumber = "123456"
        }
      };

      _mockRepo.Setup(x => x.ExistsByCodeAsync(command.EmployeeCode)).ReturnsAsync(false);
      _mockDeptService.Setup(x => x.GetByIdAsync("D1")).ReturnsAsync(new DepartmentDto { Id = "D1" });
      _mockPosService.Setup(x => x.GetByIdAsync("P1")).ReturnsAsync(new PositionDto { Id = "P1" });

      // Act
      await _createHandler.Handle(command, CancellationToken.None);

      // Assert
      _mockRepo.Verify(x => x.CreateAsync(It.Is<EmployeeEntity>(e => e.EmployeeCode == "E001")), Times.Once);
      _mockPublisher.Verify(x => x.Publish(It.IsAny<EmployeeCreatedEvent>(), It.IsAny<CancellationToken>()), Times.Once);
      _mockUnitOfWork.Verify(x => x.CommitTransactionAsync(), Times.Once);
    }

    [Fact]
    public async Task Create_Underage_ShouldThrow()
    {
      // Arrange
      var command = new CreateEmployeeCommand
      {
        EmployeeCode = "E001",
        PersonalInfo = new PersonalInfoDto
        {
          DateOfBirth = DateTime.UtcNow.AddYears(-17),
          IdentityCard = "123",
          PhoneNumber = "123",
          Gender = "Male"
        },
        JobDetails = new JobDetailsDto { JoinDate = DateTime.UtcNow }
      };
      _mockRepo.Setup(x => x.ExistsByCodeAsync(command.EmployeeCode)).ReturnsAsync(false);

      // Act & Assert
      var ex = await Assert.ThrowsAsync<ValidationException>(() => _createHandler.Handle(command, CancellationToken.None));
      Assert.Contains("18 tuổi", ex.Message);
    }

    // --- Update Employee Tests ---

    [Fact]
    public async Task Update_Valid_ShouldUpdateAndPublish()
    {
      // Arrange
      var empId = "E1";
      var version = 1;
      // Existing entity uses Domain Value Object
      var existingEmp = new EmployeeEntity
      {
        Id = empId,
        Version = version,
        JobDetails = new JobDetails { DepartmentId = "D1", PositionId = "P1" }
      };

      // Command uses DTOs
      var command = new UpdateEmployeeCommand
      {
        Id = empId,
        Version = version,
        FullName = "Updated Name",
        JobDetails = new JobDetailsDto
        {
          DepartmentId = "D1",
          PositionId = "P1",
          JoinDate = DateTime.UtcNow
        },
        PersonalInfo = new PersonalInfoDto
        {
          DateOfBirth = DateTime.UtcNow.AddYears(-25),
          IdentityCard = "999",
          PhoneNumber = "999",
          Gender = "Female"
        },
        BankDetails = new BankDetailsDto
        {
          BankName = "Bank",
          AccountNumber = "111"
        }
      };

      _mockRepo.Setup(x => x.GetByIdAsync(empId)).ReturnsAsync(existingEmp);

      // Act
      await _updateHandler.Handle(command, CancellationToken.None);

      // Assert
      _mockRepo.Verify(x => x.UpdateAsync(empId, existingEmp, version), Times.Once);
      _mockPublisher.Verify(x => x.Publish(It.IsAny<EmployeeUpdatedEvent>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Update_ConcurrencyMismatch_ShouldThrow()
    {
      // Arrange
      var empId = "E1";
      var existingEmp = new EmployeeEntity { Id = empId, Version = 2 }; // DB has v2
      var command = new UpdateEmployeeCommand { Id = empId, Version = 1 }; // Request sends v1

      _mockRepo.Setup(x => x.GetByIdAsync(empId)).ReturnsAsync(existingEmp);

      // Act & Assert
      await Assert.ThrowsAsync<ConcurrencyException>(() => _updateHandler.Handle(command, CancellationToken.None));
    }
  }
}
