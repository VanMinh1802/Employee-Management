using Employee.Application.Common.Interfaces;
using MongoDB.Driver;

namespace Employee.Infrastructure.Persistence
{
    public class MongoContext : IMongoContext
    {
        private readonly IMongoClient _client;
        public IMongoDatabase Database { get; }
        public IClientSessionHandle? Session { get; private set; }

        public MongoContext(IMongoClient client, string databaseName)
        {
            _client = client;
            Database = _client.GetDatabase(databaseName);
        }

        public async Task<IClientSessionHandle> StartSessionAsync()
        {
            Session = await _client.StartSessionAsync();
            return Session;
        }
    }
}
