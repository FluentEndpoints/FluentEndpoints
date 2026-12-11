using FluentEndpoints.Validation;

namespace FluentEndpoints.Aot.TestApp.Endpoints;

sealed record Item(string Name, int Quantity, int? Discount = null);

sealed class ItemValidator : Validator<Item>
{
    public ItemValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty();
        RuleFor(x => x.Quantity)
            .GreaterThan(0);
        RuleFor(x => x.Discount)
            .GreaterThan(0);
    }
}
