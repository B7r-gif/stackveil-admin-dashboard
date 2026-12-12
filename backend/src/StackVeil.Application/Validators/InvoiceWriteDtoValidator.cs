using FluentValidation;
using StackVeil.Application.DTOs;

namespace StackVeil.Application.Validators;

public sealed class InvoiceWriteDtoValidator : AbstractValidator<InvoiceWriteDto>
{
    public InvoiceWriteDtoValidator()
    {
        RuleFor(request => request.ClientId).NotEmpty();
        RuleFor(request => request.InvoiceNumber).NotEmpty().MaximumLength(60);
        RuleFor(request => request.CurrencyCode)
            .Length(3)
            .Matches("^[A-Za-z]{3}$");
        RuleFor(request => request.Subtotal)
            .GreaterThanOrEqualTo(0)
            .LessThanOrEqualTo(999_999_999_999.99m)
            .PrecisionScale(14, 2, true);
        RuleFor(request => request.TaxAmount)
            .GreaterThanOrEqualTo(0)
            .LessThanOrEqualTo(999_999_999_999.99m)
            .PrecisionScale(14, 2, true);
    }
}

public sealed class InvoiceStatusUpdateDtoValidator : AbstractValidator<InvoiceStatusUpdateDto>
{
    public InvoiceStatusUpdateDtoValidator()
    {
        RuleFor(request => request.Status).IsInEnum();
    }
}
