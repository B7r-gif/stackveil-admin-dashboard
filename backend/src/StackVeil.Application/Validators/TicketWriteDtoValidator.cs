using FluentValidation;
using StackVeil.Application.DTOs;

namespace StackVeil.Application.Validators;

public sealed class TicketWriteDtoValidator : AbstractValidator<TicketWriteDto>
{
    public TicketWriteDtoValidator()
    {
        RuleFor(request => request.ProjectId).NotEmpty();
        RuleFor(request => request.Subject).NotEmpty().MaximumLength(240);
        RuleFor(request => request.Description).NotEmpty().MaximumLength(12000);
        RuleFor(request => request.Priority).IsInEnum();
    }
}
