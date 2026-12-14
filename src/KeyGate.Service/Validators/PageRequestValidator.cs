using FluentValidation;
using KeyGate.Core.Dtos;

namespace KeyGate.Service.Validators;

internal sealed class PageRequestValidator : AbstractValidator<PageRequest>
{
    public PageRequestValidator()
    {
        RuleFor(request => request.Page).InclusiveBetween(1, 100_000);
        RuleFor(request => request.PageSize).InclusiveBetween(1, 100);
    }
}
