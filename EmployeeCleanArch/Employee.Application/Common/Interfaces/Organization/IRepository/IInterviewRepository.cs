using Employee.Domain.Entities.HumanResource;

namespace Employee.Application.Common.Interfaces.Organization.IRepository
{
    public interface IInterviewRepository
    {
        Task<IEnumerable<Interview>> GetAllAsync();
        Task<IEnumerable<Interview>> GetByDateAsync(DateTime date);
        Task CreateAsync(Interview entity);
        Task UpdateAsync(Interview entity);
        Task DeleteAsync(string id);
        Task ClearAllAsync();
    }
}
