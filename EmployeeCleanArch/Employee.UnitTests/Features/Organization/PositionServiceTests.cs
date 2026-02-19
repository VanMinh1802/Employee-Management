using Xunit;
using Moq;
using Employee.Application.Features.Organization.Services;
using Employee.Application.Common.Interfaces;
using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Domain.Entities.Organization;
using Employee.Application.Features.Organization.Dtos;
using System.Collections.Generic;
using System.Threading.Tasks;
using System;
using System.Linq;
using Employee.Application.Common.Exceptions;

namespace Employee.UnitTests.Features.Organization
{
    public class PositionServiceTests
    {
        private readonly Mock<IPositionRepository> _mockRepo;
        private readonly Mock<ICacheService> _mockCache;
        private readonly Mock<IEmployeeRepository> _mockEmpRepo;
        private readonly PositionService _service;

        public PositionServiceTests()
        {
            _mockRepo = new Mock<IPositionRepository>();
            _mockCache = new Mock<ICacheService>();
            _mockEmpRepo = new Mock<IEmployeeRepository>();

            _service = new PositionService(_mockRepo.Object, _mockCache.Object, _mockEmpRepo.Object);
        }

        [Fact]
        public async Task CreateAsync_ShouldCreateAndClearCache()
        {
            // Arrange
            var dto = new CreatePositionDto { Title = "Developer", Code = "DEV" };
            
            // Act
            await _service.CreateAsync(dto);

            // Assert
            _mockRepo.Verify(x => x.CreateAsync(It.Is<Position>(p => p.Title == "Developer")), Times.Once);
            _mockCache.Verify(x => x.RemoveAsync("POSITION_TREE"), Times.Once);
        }

        [Fact]
        public async Task UpdateAsync_CycleDetection_ShouldThrow()
        {
            // Scenario: Pos A -> Pos B. Update A to be child of B.
            // Logic calls IsSubordinateAsync(parentId, potentialSubordinateId).
            // ParentId is B(2). PotentialSubordinate is A(1).
            // IsSubordinateAsync("2", "1").
            // GetSubordinatesAsync("2") -> should return A(1) eventually if cycle exists?
            // Actually, existing hierarchy is A->B. So B is child of A.
            // GetSubordinatesAsync("2") returns empty (B has no children yet).
            // But wait, "A cannot be a child of its own sub-tree".
            // If A is parent of B. SubTree of A contains B.
            // If I set A.Parent = B. Then A becomes child of B.
            // Logic: IsSubordinateAsync(id="1", dto.ParentId="2")?
            // No, logic in service: 
            // IsSubordinateAsync(id, dto.ParentId): "Check if ParentId is a subordinate of current ID"
            // IsSubordinateAsync("1", "2").
            // GetSubordinatesAsync("1") -> returns [B(2)].
            // Loop: child.Id(2) == potentialSubordinateId(2) -> return true.

            // Mock Data
            var posA = new Position { Id = "1", Title = "A" };
            var posB = new Position { Id = "2", Title = "B", ParentId = "1" };
            
            _mockRepo.Setup(x => x.GetByIdAsync("1")).ReturnsAsync(posA);
            _mockRepo.Setup(x => x.GetByIdAsync("2")).ReturnsAsync(posB);
            
            // Mock hierarchy: Children of 1 includes 2.
            _mockRepo.Setup(x => x.GetSubordinatesAsync("1")).ReturnsAsync(new List<Position> { posB });
            _mockRepo.Setup(x => x.GetSubordinatesAsync("2")).ReturnsAsync(new List<Position>());

            var dto = new UpdatePositionDto { Id = "1", ParentId = "2" };

            // Act & Assert
            var ex = await Assert.ThrowsAsync<Exception>(() => _service.UpdateAsync("1", dto));
            Assert.Contains("thuộc cấp dưới", ex.Message);
        }

        [Fact]
        public async Task DeleteAsync_HasEmployees_ShouldThrow()
        {
            // Arrange
            var id = "pos_1";
            _mockEmpRepo.Setup(x => x.ExistsByPositionIdAsync(id)).ReturnsAsync(true);

            // Act & Assert
            await Assert.ThrowsAsync<ValidationException>(() => _service.DeleteAsync(id));
            _mockRepo.Verify(x => x.DeleteAsync(It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task GetTreeAsync_ShouldReturnHierarchicalStructure()
        {
            // Arrange
            var pos1 = new Position { Id = "1", Title = "Manager" };
            var pos2 = new Position { Id = "2", Title = "Staff", ParentId = "1" };
            var allPositions = new List<Position> { pos1, pos2 };

            _mockCache.Setup(x => x.GetAsync<List<PositionNodeDto>>(It.IsAny<string>()))
                .ReturnsAsync((List<PositionNodeDto>)null);
            
            _mockRepo.Setup(x => x.GetAllActiveAsync()).ReturnsAsync(allPositions);

            // Act
            var result = await _service.GetTreeAsync();

            // Assert
            Assert.Single(result); // 1 Root
            Assert.Equal("Manager", result[0].Title);
            Assert.Single(result[0].Children); // 1 Child
            Assert.Equal("Staff", result[0].Children[0].Title);
            
            _mockCache.Verify(x => x.SetAsync("POSITION_TREE", It.IsAny<List<PositionNodeDto>>(), It.IsAny<TimeSpan>()), Times.Once);
        }
    }
}
