using StackVeil.Domain.Enums;

namespace StackVeil.Application.DTOs;

public sealed record InvoiceWriteDto(
    Guid ClientId,
    Guid? ProjectId,
    string InvoiceNumber,
    string CurrencyCode,
    decimal Subtotal,
    decimal TaxAmount,
    DateOnly? DueDate);

public sealed record InvoiceStatusUpdateDto(InvoiceStatus Status);
