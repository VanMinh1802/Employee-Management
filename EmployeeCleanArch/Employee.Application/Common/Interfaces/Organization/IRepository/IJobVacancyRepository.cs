using Employee.Domain.Entities.HumanResource;

namespace Employee.Application.Common.Interfaces.Organization.IRepository
{
    public interface IJobVacancyRepository
    {
        Task<IEnumerable<JobVacancy>> GetAllAsync();
        Task<JobVacancy?> GetByIdAsync(string id);
        Task CreateAsync(JobVacancy entity);
        Task UpdateAsync(JobVacancy entity);
        Task DeleteAsync(string id);
        Task ClearAllAsync();
    }
}
