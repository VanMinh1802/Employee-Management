using Xunit;
using Moq;
using Employee.Application.Features.Recruitment.Services;
using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Domain.Entities.HumanResource;
using Employee.Application.Features.Recruitment.Dtos;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;

namespace Employee.UnitTests.Features.Recruitment
{
  public class JobVacancyServiceTests
  {
    private readonly Mock<IJobVacancyRepository> _mockRepo;
    private readonly JobVacancyService _service;

    public JobVacancyServiceTests()
    {
      _mockRepo = new Mock<IJobVacancyRepository>();
      _service = new JobVacancyService(_mockRepo.Object);
    }

    [Fact]
    public async Task GetAllAsync_ShouldReturnDtos()
    {
      // Arrange
      var vacancies = new List<JobVacancy>
            {
                new JobVacancy { Id = "1", Title = "Dev" },
                new JobVacancy { Id = "2", Title = "Tester" }
            };
      _mockRepo.Setup(x => x.GetAllAsync()).ReturnsAsync(vacancies);

      // Act
      var result = await _service.GetAllAsync();

      // Assert
      Assert.Equal(2, result.Count());
      _mockRepo.Verify(x => x.GetAllAsync(), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_ShouldCallRepo()
    {
      // Arrange
      var dto = new JobVacancyDto { Title = "Dev" };

      // Act
      await _service.CreateAsync(dto);

      // Assert
      _mockRepo.Verify(x => x.CreateAsync(It.IsAny<JobVacancy>()), Times.Once);
    }

    [Fact]
    public async Task CloseAsync_ShouldUpdateStatus()
    {
      // Arrange
      var id = "vac_1";
      var vacancy = new JobVacancy { Id = id, Status = "Open" };

      _mockRepo.Setup(x => x.GetByIdAsync(id)).ReturnsAsync(vacancy);

      // Act
      await _service.CloseAsync(id);

      // Assert
      Assert.Equal("Closed", vacancy.Status);
      _mockRepo.Verify(x => x.UpdateAsync(It.IsAny<JobVacancy>()), Times.Once);
    }
  }
}
