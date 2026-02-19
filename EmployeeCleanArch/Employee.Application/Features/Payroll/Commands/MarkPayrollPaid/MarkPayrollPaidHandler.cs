using Employee.Application.Common.Exceptions;
using Employee.Application.Common.Interfaces.Organization.IRepository;
using MediatR;

namespace Employee.Application.Features.Payroll.Commands.MarkPayrollPaid
{
  public class MarkPayrollPaidHandler : IRequestHandler<MarkPayrollPaidCommand>
  {
    private readonly IPayrollRepository _repo;

    public MarkPayrollPaidHandler(IPayrollRepository repo)
    {
      _repo = repo;
    }

    public async Task Handle(MarkPayrollPaidCommand request, CancellationToken cancellationToken)
    {
      var entity = await _repo.GetByIdAsync(request.PayrollId);
      if (entity == null) throw new NotFoundException($"Payroll {request.PayrollId} not found");

      // Update status
      if (request.IsPaid)
      {
        entity.Status = "Paid";
        entity.PaidDate = DateTime.UtcNow;
      }
      else
      {
        // If unmarking paid, revert to Approved? or Draft?
        // Assuming Approved for now as it's the step before payment
        entity.Status = "Approved";
        entity.PaidDate = null;
      }
      // entity.IsPaid = request.IsPaid; // Removed as it doesn't exist
      // entity.PaymentDate = ... // Renamed to PaidDate

      await _repo.UpdateAsync(request.PayrollId, entity);
    }
  }
}
