using Microsoft.Extensions.DependencyInjection;
using System.Reflection;
using FluentValidation;
using MediatR;
using Employee.Application.Common.Behaviors;

namespace Employee.Application
{
  public static class DependencyInjection
  {
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
      var assembly = Assembly.GetExecutingAssembly();

      // Register MediatR
      services.AddMediatR(cfg =>
      {
        cfg.RegisterServicesFromAssembly(assembly);
        // M2-FIX: Add validation pipeline behavior
        cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
      });

      // Register FluentValidation
      services.AddValidatorsFromAssembly(assembly);

      return services;
    }
  }
}
