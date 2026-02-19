using MongoDB.Driver;

namespace Employee.Application.Common.Interfaces
{
    public interface IMongoContext
    {
        IMongoDatabase Database { get; }
        IClientSessionHandle? Session { get; }
        Task<IClientSessionHandle> StartSessionAsync();
    }
}
