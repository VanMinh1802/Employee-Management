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
    public class InterviewServiceTests
    {
        private readonly Mock<IInterviewRepository> _mockRepo;
        private readonly InterviewService _service;

        public InterviewServiceTests()
        {
            _mockRepo = new Mock<IInterviewRepository>();
            _service = new InterviewService(_mockRepo.Object);
        }

        [Fact]
        public async Task GetByCandidateIdAsync_ShouldFilterByCandidate()
        {
            // Arrange
            var candidateId = "c1";
            var interviews = new List<Interview>
            {
                new Interview { Id = "i1", CandidateId = "c1" },
                new Interview { Id = "i2", CandidateId = "c2" },
                new Interview { Id = "i3", CandidateId = "c1" }
            };
            _mockRepo.Setup(x => x.GetAllAsync()).ReturnsAsync(interviews);

            // Act
            var result = await _service.GetByCandidateIdAsync(candidateId);

            // Assert
            Assert.Equal(2, result.Count());
            Assert.All(result, r => Assert.Equal(candidateId, r.CandidateId));
        }

        [Fact]
        public async Task UpdateResultAsync_ValidStatus_ShouldUpdate()
        {
            // Arrange
            var id = "i1";
            var interview = new Interview { Id = id, Status = "Scheduled" };
            var allInterviews = new List<Interview> { interview };
            _mockRepo.Setup(x => x.GetAllAsync()).ReturnsAsync(allInterviews); // Service calls GetAllAsync then finds by ID

            var dto = new UpdateInterviewResultDto { Status = "Completed", Feedback = "Good" };

            // Act
            await _service.UpdateResultAsync(id, dto);

            // Assert
            Assert.Equal("Completed", interview.Status);
            Assert.Equal("Good", interview.Feedback);
            _mockRepo.Verify(x => x.UpdateAsync(It.IsAny<Interview>()), Times.Once);
        }

        [Fact]
        public async Task UpdateResultAsync_InvalidStatus_ShouldThrow()
        {
            // Arrange
            var id = "i1";
            var interview = new Interview { Id = id, Status = "Scheduled" };
            var allInterviews = new List<Interview> { interview };
            _mockRepo.Setup(x => x.GetAllAsync()).ReturnsAsync(allInterviews);

            var dto = new UpdateInterviewResultDto { Status = "Invalid" };

            // Act & Assert
            await Assert.ThrowsAsync<ValidationException>(() => _service.UpdateResultAsync(id, dto));
        }
    }
}
