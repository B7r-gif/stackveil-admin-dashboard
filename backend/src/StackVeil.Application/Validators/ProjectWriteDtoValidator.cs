using FluentValidation;
using StackVeil.Application.DTOs;

namespace StackVeil.Application.Validators;

public sealed class ProjectWriteDtoValidator : AbstractValidator<ProjectWriteDto>
{
    public ProjectWriteDtoValidator()
    {
        RuleFor(request => request.OwnerUserId).NotEmpty();
        RuleFor(request => request.ProjectCode).NotEmpty().MaximumLength(40).Matches("^[A-Za-z0-9][A-Za-z0-9_-]*$");
        RuleFor(request => request.Name).NotEmpty().MaximumLength(200);
        RuleFor(request => request.Description).MaximumLength(8000);
        RuleFor(request => request.Status).IsInEnum();
        RuleFor(request => request.TargetEndDate)
            .Must((request, targetEndDate) =>
                request.StartDate is null || targetEndDate is null || targetEndDate >= request.StartDate)
            .WithMessage("Target end date must be on or after the start date.");
    }
}
