using FluentValidation;
using StackVeil.Application.DTOs;

namespace StackVeil.Application.Validators;

public sealed class CreateUserRequestValidator : AbstractValidator<CreateUserRequest>
{
    public CreateUserRequestValidator()
    {
        RuleFor(request => request.Email).NotEmpty().EmailAddress().MaximumLength(320);
        RuleFor(request => request.DisplayName).NotEmpty().MaximumLength(160);
        RuleFor(request => request.Password).NotEmpty().MinimumLength(12).MaximumLength(256);
        RuleFor(request => request.RoleKeys).NotEmpty();
        RuleForEach(request => request.RoleKeys).NotEmpty().MaximumLength(32);
    }
}

public sealed class UpdateUserRolesRequestValidator : AbstractValidator<UpdateUserRolesRequest>
{
    public UpdateUserRolesRequestValidator()
    {
        RuleFor(request => request.RoleKeys).NotEmpty();
        RuleForEach(request => request.RoleKeys).NotEmpty().MaximumLength(32);
    }
}
