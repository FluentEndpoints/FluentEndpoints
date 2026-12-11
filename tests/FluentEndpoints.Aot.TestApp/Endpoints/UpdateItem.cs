using FluentEndpoints.Validation;
using Microsoft.AspNetCore.Mvc;

namespace FluentEndpoints.Aot.TestApp.Endpoints;

sealed class ItemUpdate
{
    public int Id { get; set; }

    [FromBody]
    public required Item Item { get; set; }
}

sealed class ItemUpdateValidator : Validator<ItemUpdate>
{
    public ItemUpdateValidator()
        => RuleFor(x => x.Item)
            .SetValidator<ItemValidator>();
}

sealed class UpdateItem : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPut("/items/{id:int}");

    public string Handle([AsParameters] ItemUpdate update) => $"{update.Id}:{update.Item.Name}:{update.Item.Quantity}";
}
