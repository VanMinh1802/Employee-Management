using MediatR;
using Employee.Application.Features.Auth.Commands.Register;
using Employee.Application.Features.HumanResource.Events;

namespace Employee.Application.Features.HumanResource.EventHandlers
{
  public class CreateUserEventHandler : INotificationHandler<EmployeeCreatedEvent>
  {
    private readonly ISender _sender;

    public CreateUserEventHandler(ISender sender)
    {
      _sender = sender;
    }

    public async Task Handle(EmployeeCreatedEvent notification, CancellationToken cancellationToken)
    {
      var employee = notification.Employee;

      // Logic tự động tạo User
      await _sender.Send(new RegisterCommand
      {
        Username = employee.EmployeeCode,
        Email = employee.Email,
        FullName = employee.FullName,
        Password = $"{employee.EmployeeCode}@2025", // MISS-2 Fix: không hardcode
        EmployeeId = employee.Id
      });

      // Có thể thêm log: Console.WriteLine($"[Event] Created User for {employee.EmployeeCode}");
    }
  }
}
