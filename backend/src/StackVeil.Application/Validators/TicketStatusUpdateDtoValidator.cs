using FluentValidation;
using StackVeil.Application.DTOs;

namespace StackVeil.Application.Validators;

public sealed class TicketStatusUpdateDtoValidator : AbstractValidator<TicketStatusUpdateDto>
{
    public TicketStatusUpdateDtoValidator()
    {
        RuleFor(request => request.Status).IsInEnum();
    }
}
