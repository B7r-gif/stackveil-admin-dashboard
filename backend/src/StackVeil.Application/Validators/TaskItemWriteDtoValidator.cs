using FluentValidation;
using StackVeil.Application.DTOs;

namespace StackVeil.Application.Validators;

public sealed class TaskItemWriteDtoValidator : AbstractValidator<TaskItemWriteDto>
{
    public TaskItemWriteDtoValidator()
    {
        RuleFor(request => request.ProjectId).NotEmpty();
        RuleFor(request => request.Title).NotEmpty().MaximumLength(240);
        RuleFor(request => request.Description).MaximumLength(12000);
        RuleFor(request => request.Status).IsInEnum();
        RuleFor(request => request.Priority).IsInEnum();
    }
}
