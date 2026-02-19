using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Domain.Entities.HumanResource;
using Employee.Domain.Entities.Common;
using MongoDB.Driver;

namespace Employee.Infrastructure.Repositories.HumanResource
{
  public class CandidateRepository : ICandidateRepository
  {
    private readonly IMongoCollection<Candidate> _collection;

    public CandidateRepository(IMongoDatabase database)
    {
      _collection = database.GetCollection<Candidate>("candidates");
    }

    public async Task<IEnumerable<Candidate>> GetAllAsync()
    {
      return await _collection.Find(x => x.IsDeleted != true).ToListAsync();
    }

    public async Task<Candidate?> GetByIdAsync(string id)
    {
      return await _collection.Find(x => x.Id == id && x.IsDeleted != true).FirstOrDefaultAsync();
    }

    public async Task<IEnumerable<Candidate>> GetByVacancyIdAsync(string vacancyId)
    {
      return await _collection.Find(x => x.JobVacancyId == vacancyId && x.IsDeleted != true).ToListAsync();
    }

    public async Task CreateAsync(Candidate entity)
    {
      await _collection.InsertOneAsync(entity);
    }

    public async Task UpdateAsync(Candidate entity)
    {
      await _collection.ReplaceOneAsync(x => x.Id == entity.Id, entity);
    }

    public async Task DeleteAsync(string id)
    {
      var update = Builders<Candidate>.Update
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
