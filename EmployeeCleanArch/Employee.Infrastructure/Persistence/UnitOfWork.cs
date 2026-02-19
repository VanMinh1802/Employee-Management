using Employee.Application.Common.Interfaces;

namespace Employee.Infrastructure.Persistence
{
  public class UnitOfWork : IUnitOfWork
  {
    private readonly IMongoContext _context;

    public UnitOfWork(IMongoContext context)
    {
      _context = context;
    }

    public async Task BeginTransactionAsync()
    {
      var session = await _context.StartSessionAsync();
      try
      {
        session.StartTransaction();
      }
      catch (MongoDB.Driver.MongoCommandException ex) when (ex.Code == 20 || ex.Message.Contains("Standalone servers do not support transactions"))
      {
        // Standalone servers indicate local dev env usually. 
        // We suppress the error to allow operations to proceed without transaction.
        // In production (Replica Set), this should not happen.
        Console.WriteLine($"⚠️ [UnitOfWork] Warning: {ex.Message}. Proceeding without transaction.");
      }
      catch (Exception ex)
      {
        // Fallback for generic error message matching if Code isn't 20
        if (ex.Message.Contains("Standalone servers do not support transactions"))
        {
          Console.WriteLine($"⚠️ [UnitOfWork] Warning: {ex.Message}. Proceeding without transaction.");
        }
        else
        {
          throw;
        }
      }
    }

    public async Task CommitTransactionAsync()
    {
      if (_context.Session != null && _context.Session.IsInTransaction)
      {
        await _context.Session.CommitTransactionAsync();
      }
    }

    public async Task RollbackTransactionAsync()
    {
      if (_context.Session != null && _context.Session.IsInTransaction)
      {
        await _context.Session.AbortTransactionAsync();
      }
    }

    public void Dispose()
    {
      _context.Session?.Dispose();
    }
  }
}
