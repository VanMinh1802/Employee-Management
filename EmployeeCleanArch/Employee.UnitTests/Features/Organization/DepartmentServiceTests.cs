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
    public class DepartmentServiceTests
    {
        private readonly Mock<IDepartmentRepository> _mockRepo;
        private readonly Mock<ICacheService> _mockCache;
        private readonly Mock<IEmployeeRepository> _mockEmpRepo;
        private readonly DepartmentService _service;

        public DepartmentServiceTests()
        {
            _mockRepo = new Mock<IDepartmentRepository>();
            _mockCache = new Mock<ICacheService>();
            _mockEmpRepo = new Mock<IEmployeeRepository>();

            _service = new DepartmentService(_mockRepo.Object, _mockCache.Object, _mockEmpRepo.Object);
        }

        [Fact]
        public async Task CreateAsync_ShouldCreateAndClearCache()
        {
            // Arrange
            var dto = new CreateDepartmentDto { Name = "IT", Code = "IT_01" };
            
            // Act
            await _service.CreateAsync(dto);

            // Assert
            _mockRepo.Verify(x => x.CreateAsync(It.Is<Department>(d => d.Name == "IT")), Times.Once);
            _mockCache.Verify(x => x.RemoveAsync("DEPARTMENT_TREE"), Times.Once);
        }

        [Fact]
        public async Task UpdateAsync_CycleDetection_ShouldThrow()
        {
            // Scenario: Dept A -> Dept B. Update A to be child of B.
            // A (id=1), B (id=2, Parent=1).
            // Try Update A: ParentId = 2.
            // IsDescendant(parentId=2, potentialDescendant=1)?
            // GetChildren(2) -> returns nothing initially?
            // Wait, Cycle Logic:
            // "Check if ParentId (2) is a descendant of the current department (1)"
            
            // Mock Data
            var deptA = new Department { Id = "1", Name = "A" };
            var deptB = new Department { Id = "2", Name = "B", ParentId = "1" };
            
            _mockRepo.Setup(x => x.GetByIdAsync("1")).ReturnsAsync(deptA);
            _mockRepo.Setup(x => x.GetByIdAsync("2")).ReturnsAsync(deptB); // Parent exists
            
            // Mock hierarchy: Children of 1 includes 2.
            _mockRepo.Setup(x => x.GetChildrenAsync("1")).ReturnsAsync(new List<Department> { deptB });
            _mockRepo.Setup(x => x.GetChildrenAsync("2")).ReturnsAsync(new List<Department>());

            var dto = new UpdateDepartmentDto { Id = "1", ParentId = "2" };

            // Logic in Service:
            // var isDescendant = await IsDescendantAsync(id="1", dto.ParentId="2");
            // IsDescendantAsync("1", "2"):
            //   children = GetChildrenAsync("1") -> [B(id=2)]
            //   Loop: child.Id (2) == potentialDescendantId (2) -> return true.

            // Act & Assert
            var ex = await Assert.ThrowsAsync<Exception>(() => _service.UpdateAsync("1", dto));
            Assert.Contains("child of its own sub-tree", ex.Message);
        }

        [Fact]
        public async Task DeleteAsync_HasEmployees_ShouldThrow()
        {
            // Arrange
            var id = "dept_1";
            _mockEmpRepo.Setup(x => x.ExistsByDepartmentIdAsync(id)).ReturnsAsync(true);

            // Act & Assert
            await Assert.ThrowsAsync<ValidationException>(() => _service.DeleteAsync(id));
            _mockRepo.Verify(x => x.DeleteAsync(It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task GetTreeAsync_ShouldReturnHierarchicalStructure()
        {
            // Arrange
            var dept1 = new Department { Id = "1", Name = "Root" };
            var dept2 = new Department { Id = "2", Name = "Child", ParentId = "1" };
            var allDepts = new List<Department> { dept1, dept2 };

            _mockCache.Setup(x => x.GetAsync<List<DepartmentNodeDto>>(It.IsAny<string>()))
                .ReturnsAsync((List<DepartmentNodeDto>)null);
            
            _mockRepo.Setup(x => x.GetAllActiveAsync()).ReturnsAsync(allDepts);
            _mockEmpRepo.Setup(x => x.GetNamesByIdsAsync(It.IsAny<List<string>>()))
                .ReturnsAsync(new Dictionary<string, (string, string)>());

            // Act
            var result = await _service.GetTreeAsync();

            // Assert
            Assert.Single(result); // 1 Root
            Assert.Equal("Root", result[0].Name);
            Assert.Single(result[0].Children); // 1 Child
            Assert.Equal("Child", result[0].Children[0].Name);
            
            _mockCache.Verify(x => x.SetAsync("DEPARTMENT_TREE", It.IsAny<List<DepartmentNodeDto>>(), It.IsAny<TimeSpan>()), Times.Once);
        }
    }
}
