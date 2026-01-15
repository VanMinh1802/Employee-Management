using EmployeeManagementApi.Dtos;
using FluentValidation;

namespace EmployeeManagementApi.Validators;

public class EmployeeValidator : AbstractValidator<CreateUpdateEmployeeDto>//ke thua tu AbstractValidator de tao validator cho CreateUpdateEmployeeDto
{
    public EmployeeValidator()
    {
        RuleFor(e => e.Name)
            .NotEmpty().WithMessage("Name is required")
            .MaximumLength(100).WithMessage("Name cannot exceed 100 characters");
        RuleFor(e => e.FullName)
            .NotEmpty().WithMessage("FullName is required")
            .MaximumLength(200).WithMessage("FullName cannot exceed 200 characters");
        RuleFor(e => e.Code)
            .NotEmpty().WithMessage("Code is required")
            .MaximumLength(50).WithMessage("Code cannot exceed 50 characters");
        RuleFor(e => e.Department)
            .MaximumLength(100).WithMessage("Department cannot exceed 100 characters");
        RuleFor(e => e.Salary)
            .GreaterThanOrEqualTo(0).WithMessage("Salary must be a non-negative value");
    }
}