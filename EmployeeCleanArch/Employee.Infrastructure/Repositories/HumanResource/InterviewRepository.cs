using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Domain.Entities.HumanResource;
using Employee.Domain.Entities.Common;
using MongoDB.Driver;
using System;

namespace Employee.Infrastructure.Repositories.HumanResource
{
  public class InterviewRepository : IInterviewRepository
  {
    private readonly IMongoCollection<Interview> _collection;

    public InterviewRepository(IMongoDatabase database)
    {
      _collection = database.GetCollection<Interview>("interviews");
    }

    public async Task<IEnumerable<Interview>> GetAllAsync()
    {
      return await _collection.Find(x => x.IsDeleted != true).ToListAsync();
    }

    public async Task<IEnumerable<Interview>> GetByDateAsync(DateTime date)
    {
      var start = date.Date;
      var end = start.AddDays(1);
      return await _collection.Find(x => x.ScheduledTime >= start && x.ScheduledTime < end).ToListAsync();
    }

    public async Task CreateAsync(Interview entity)
    {
      await _collection.InsertOneAsync(entity);
    }

    public async Task UpdateAsync(Interview entity)
    {
      await _collection.ReplaceOneAsync(x => x.Id == entity.Id, entity);
    }

    public async Task DeleteAsync(string id)
    {
      var update = Builders<Interview>.Update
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
