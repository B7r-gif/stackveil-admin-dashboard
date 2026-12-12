using FluentValidation;
using StackVeil.Application.DTOs;

namespace StackVeil.Application.Validators;

public sealed class TaskItemStatusUpdateDtoValidator : AbstractValidator<TaskItemStatusUpdateDto>
{
    public TaskItemStatusUpdateDtoValidator()
    {
        RuleFor(request => request.Status).IsInEnum();
    }
}
