using FluentValidation;
using StackVeil.Application.DTOs;

namespace StackVeil.Application.Validators;

public sealed class ClientWriteDtoValidator : AbstractValidator<ClientWriteDto>
{
    public ClientWriteDtoValidator()
    {
        RuleFor(request => request.Name).NotEmpty().MaximumLength(200);
        RuleFor(request => request.CompanyName).MaximumLength(200);
        RuleFor(request => request.PrimaryContactName).MaximumLength(160);
        RuleFor(request => request.PrimaryContactEmail).EmailAddress().When(request => !string.IsNullOrWhiteSpace(request.PrimaryContactEmail));
        RuleFor(request => request.PrimaryContactEmail).MaximumLength(320);
        RuleFor(request => request.Phone).MaximumLength(40);
        RuleFor(request => request.Notes).MaximumLength(8000);
        RuleFor(request => request.Status).IsInEnum();
    }
}
