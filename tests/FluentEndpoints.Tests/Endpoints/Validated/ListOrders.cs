using FluentEndpoints.Validation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FluentEndpoints.Tests.Endpoints.Validated;

sealed record Page(int Number, [FromQuery(Name = "size")] int Size);

sealed class PageValidator : Validator<Page>
{
    public PageValidator()
    {
        RuleFor(x => x.Number).GreaterThan(0);
        RuleFor(x => x.Size).LessThanOrEqualTo(100);
    }
}

sealed class ListOrders : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/validated/orders");

    public string Handle([AsParameters] Page page) => $"{page.Number}:{page.Size}";
}
