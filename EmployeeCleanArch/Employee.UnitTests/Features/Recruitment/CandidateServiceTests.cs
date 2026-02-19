using Xunit;
using Moq;
using Employee.Application.Features.Recruitment.Services;
using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Domain.Entities.HumanResource;
using Employee.Application.Features.Recruitment.Dtos;
using Employee.Application.Common.Exceptions;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;

namespace Employee.UnitTests.Features.Recruitment
{
  public class CandidateServiceTests
  {
    private readonly Mock<ICandidateRepository> _mockRepo;
    private readonly CandidateService _service;

    public CandidateServiceTests()
    {
      _mockRepo = new Mock<ICandidateRepository>();
      _service = new CandidateService(_mockRepo.Object);
    }

    [Fact]
    public async Task GetByVacancyIdAsync_ShouldReturnDtos()
    {
      // Arrange
      var vacancyId = "vac_1";
      var candidates = new List<Candidate>
            {
                new Candidate { Id = "c1", FullName = "John", JobVacancyId = vacancyId },
                new Candidate { Id = "c2", FullName = "Jane", JobVacancyId = vacancyId }
            };
      _mockRepo.Setup(x => x.GetByVacancyIdAsync(vacancyId)).ReturnsAsync(candidates);

      // Act
      var result = await _service.GetByVacancyIdAsync(vacancyId);

      // Assert
      Assert.Equal(2, result.Count());
      _mockRepo.Verify(x => x.GetByVacancyIdAsync(vacancyId), Times.Once);
    }

    [Fact]
    public async Task UpdateStatusAsync_ValidStatus_ShouldUpdate()
    {
      // Arrange
      var id = "c1";
      var candidate = new Candidate { Id = id, Status = "Applied" };
      _mockRepo.Setup(x => x.GetByIdAsync(id)).ReturnsAsync(candidate);

      // Act
      await _service.UpdateStatusAsync(id, "Hired");

      // Assert
      Assert.Equal("Hired", candidate.Status);
      _mockRepo.Verify(x => x.UpdateAsync(It.IsAny<Candidate>()), Times.Once);
    }

    [Fact]
    public async Task UpdateStatusAsync_InvalidStatus_ShouldThrow()
    {
      // Arrange
      var id = "c1";
      var candidate = new Candidate { Id = id, Status = "Applied" };
      _mockRepo.Setup(x => x.GetByIdAsync(id)).ReturnsAsync(candidate);

      // Act & Assert
      await Assert.ThrowsAsync<ValidationException>(() => _service.UpdateStatusAsync(id, "InvalidStatus"));
    }
  }
}
