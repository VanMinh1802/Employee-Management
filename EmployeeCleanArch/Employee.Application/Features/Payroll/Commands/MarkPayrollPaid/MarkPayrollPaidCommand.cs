using MediatR;

namespace Employee.Application.Features.Payroll.Commands.MarkPayrollPaid
{
    public class MarkPayrollPaidCommand : IRequest
    {
        public string PayrollId { get; set; } = string.Empty;
        public bool IsPaid { get; set; }
    }
}
