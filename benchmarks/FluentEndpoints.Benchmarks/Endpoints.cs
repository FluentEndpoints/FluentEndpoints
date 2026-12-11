using System.Globalization;
using System.Reflection;
using System.Text.Json.Serialization;
using FluentEndpoints.Validation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace FluentEndpoints.Benchmarks;

sealed record Item(string Name, int Quantity);

sealed record Order(string Name, int Quantity);

sealed class OrderValidator : Validator<Order>
{
    public OrderValidator()
    {
        RuleFor(x => x.Name).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0);
    }
}

sealed record SearchQuery(
    [FromQuery] string Term,
    [FromQuery] int Page,
    [FromHeader(Name = "X-Tenant")] string Tenant);

sealed record Paging(int Page) : IBindableFromHttpContext<Paging>
{
    public static ValueTask<Paging?> BindAsync(HttpContext context, ParameterInfo parameter)
        => ValueTask.FromResult<Paging?>(
            int.TryParse(context.Request.Query["page"], CultureInfo.InvariantCulture, out var page)
                ? new(page)
                : null);
}

sealed class Clock
{
    public DateTimeOffset Now { get; } = DateTimeOffset.UnixEpoch;
}

sealed record Product([property: JsonPropertyName("name")] string Name);

sealed record CartLine(Product Product, int Quantity);

sealed record Cart(List<CartLine> Lines);

sealed class CartValidator : Validator<Cart>
{
    public CartValidator()
        => RuleForEach(x => x.Lines)
            .ChildRules(line => line
                .RuleFor(x => x.Product)
                .ChildRules(product => product.RuleFor(x => x.Name).NotEmpty()));
}

sealed record Batch(List<Item> Items);

sealed class BatchValidator : Validator<Batch>
{
    public BatchValidator()
        => RuleForEach(x => x.Items).ChildRules(item => item.RuleFor(x => x.Name).NotEmpty());
}

sealed class SaveItem : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPut("/items/{id}");

    public Item Handle(int id, int version, Item item) => item;
}

sealed class SaveFilteredItem : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapPut("/filtered/items/{id}")
            .AddEndpointFilter((context, next) => next(context));

    public Item Handle(int id, int version, Item item) => item;
}

sealed class SaveOrder : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPut("/orders/{id}");

    public Order Handle(int id, int version, Order order) => order;
}

sealed class SaveSuspendedItem : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPut("/suspended/items/{id}");

    public async Task<Item> Handle(int id, int version, Item item)
    {
        await Task.Yield();

        return item;
    }
}

sealed class SaveSuspendedFilteredItem : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapPut("/suspended/filtered/items/{id}")
            .AddEndpointFilter((context, next) => next(context));

    public async Task<Item> Handle(int id, int version, Item item)
    {
        await Task.Yield();

        return item;
    }
}

sealed class GetItem : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/items/{id}");

    public Item Handle(int id) => new("pen", id);
}

sealed class GetValues : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/values");

    public int Handle(int number, int? optional, Guid id, DayOfWeek day, string name) => number;
}

sealed class Search : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/search");

    public int Handle([AsParameters] SearchQuery query) => query.Page;
}

sealed class GetText : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/text");

    public string Handle() => "ok";
}

sealed class GetResult : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/results/{id}");

    public Results<Ok<Item>, NotFound> Handle(int id)
        => id > 0 ? TypedResults.Ok(new Item("pen", id)) : TypedResults.NotFound();
}

sealed class GetPaged : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/paged");

    public int Handle(Paging paging) => paging.Page;
}

sealed class SaveItems : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPut("/items");

    public int Handle(List<Item> items) => items.Count;
}

sealed class GetClock(Clock clock) : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/clock/{id}");

    public DateTimeOffset Handle(int id) => clock.Now.AddDays(id);
}

sealed class SaveCart : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/carts");

    public int Handle(Cart cart) => cart.Lines.Count;
}

sealed class SaveBatch : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/batches");

    public int Handle(Batch batch) => batch.Items.Count;
}
