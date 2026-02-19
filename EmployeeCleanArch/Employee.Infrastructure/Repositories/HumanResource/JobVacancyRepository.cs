using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Domain.Entities.HumanResource;
using Employee.Domain.Entities.Common;
using MongoDB.Driver;

namespace Employee.Infrastructure.Repositories.HumanResource
{
  public class JobVacancyRepository : IJobVacancyRepository
  {
    private readonly IMongoCollection<JobVacancy> _collection;

    public JobVacancyRepository(IMongoDatabase database)
    {
      _collection = database.GetCollection<JobVacancy>("job_vacancies");
    }

    public async Task<IEnumerable<JobVacancy>> GetAllAsync()
    {
      return await _collection.Find(x => x.IsDeleted != true).ToListAsync();
    }

    public async Task<JobVacancy?> GetByIdAsync(string id)
    {
      return await _collection.Find(x => x.Id == id && x.IsDeleted != true).FirstOrDefaultAsync();
    }

    public async Task CreateAsync(JobVacancy entity)
    {
      await _collection.InsertOneAsync(entity);
    }

    public async Task UpdateAsync(JobVacancy entity)
    {
      await _collection.ReplaceOneAsync(x => x.Id == entity.Id, entity);
    }

    public async Task DeleteAsync(string id)
    {
      var update = Builders<JobVacancy>.Update
          .Set(x => x.IsDeleted, true)
          .Set(x => x.UpdatedAt, DateTime.UtcNow);
      await _collection.UpdateOneAsync(x => x.Id == id, update);
    }

    public async Task ClearAllAsync()
    {
      await _collection.DeleteManyAsync(_ => true);
    }
  }
}
