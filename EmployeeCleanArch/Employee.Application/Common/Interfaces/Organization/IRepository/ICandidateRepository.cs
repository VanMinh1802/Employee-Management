using Employee.Domain.Entities.HumanResource;

namespace Employee.Application.Common.Interfaces.Organization.IRepository
{
    public interface ICandidateRepository
    {
        Task<IEnumerable<Candidate>> GetAllAsync();
        Task<Candidate?> GetByIdAsync(string id);
        Task<IEnumerable<Candidate>> GetByVacancyIdAsync(string vacancyId);
        Task CreateAsync(Candidate entity);
        Task UpdateAsync(Candidate entity);
        Task DeleteAsync(string id);
        Task ClearAllAsync();
    }
}
