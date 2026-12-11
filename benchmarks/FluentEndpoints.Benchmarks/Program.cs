using System.Diagnostics;
using System.Runtime;
using System.Text.Json.Nodes;
using FluentEndpoints;
using FluentEndpoints.Benchmarks;
using FluentEndpoints.Tests.Harness;
using FluentEndpoints.Validation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

if (args is not ["measure", .. var options]
    || Sampler.Option(options, "--mapping") is not (null or "generated" or "rdf"))
{
    await Console.Error.WriteLineAsync(
        "Usage: FluentEndpoints.Benchmarks measure [--mapping generated|rdf] [--filter <regex>] [--batches <n>] "
        + "[--batch-ms <n>] [--warmup-ms <n>]");

    return 1;
}

var mapping = Sampler.Option(options, "--mapping") ?? "generated";
string[] validated = [nameof(SaveOrder), nameof(SaveCart), nameof(SaveBatch)];
var started = Counters.Read();

var builder = WebApplication.CreateSlimBuilder(
    new WebApplicationOptions { EnvironmentName = "Production", ContentRootPath = AppContext.BaseDirectory });
builder.Logging.ClearProviders();
builder.Services.AddFluentEndpoints();
builder.Services.AddSingleton<Clock>();
await using var app = builder.Build();

if (mapping == "rdf")
{
    app.MapWithRdf(typeof(Program).Assembly, type => !validated.Contains(type.Name));
    MapValidated<SaveOrder, Order>(2);
    MapValidated<SaveCart, Cart>(0);
    MapValidated<SaveBatch, Batch>(0);
}
else
{
    app.MapFluentEndpoints();
}

var handlers = ((IEndpointRouteBuilder)app).DataSources
    .SelectMany(source => source.Endpoints)
    .ToDictionary(
        endpoint => endpoint.Metadata.GetRequiredMetadata<IEndpointNameMetadata>().EndpointName,
        endpoint => endpoint.RequestDelegate!);
var built = Counters.Read();

var scopes = app.Services.GetRequiredService<IServiceScopeFactory>();
var exchanges = RequestShape.All
    .Select(shape => new Exchange(shape, shape.Endpoint is null ? null : handlers[shape.Endpoint], scopes))
    .ToArray();
var firstHits = exchanges
    .Where(exchange => exchange.Shape.Endpoint is not null)
    .DistinctBy(exchange => exchange.Shape.Endpoint)
    .ToArray();
var hitting = Counters.Read();

foreach (var exchange in firstHits)
{
    exchange.SendAsync().AsTask().GetAwaiter().GetResult();
}

var hit = Counters.Read();
WriteCold("Startup.Build", started, built);
WriteCold("Startup.FirstHit", hitting, hit);

foreach (var exchange in exchanges.Where(exchange => exchange.Shape.Status is not null))
{
    var shape = exchange.Shape;

    await exchange.SendAsync((status, body) =>
    {
        if (status != shape.Status)
        {
            throw new InvalidOperationException(
                $"{mapping} {shape.Scenario} answered {status} instead of {shape.Status}.");
        }

        if (status == 400
            && (mapping == "generated" || validated.Contains(shape.Endpoint))
            && (body.Length == 0 || JsonNode.Parse(body)?["errors"] is null))
        {
            throw new InvalidOperationException($"{mapping} {shape.Scenario} answered 400 without errors: {body}");
        }
    });
}

await Sampler.MeasureAsync(
    [.. exchanges.Select(exchange => new Scenario(exchange.Shape.Scenario, () => exchange.SendAsync()))],
    options,
    Console.Out);

return 0;

void MapValidated<TEndpoint, TBody>(int index)
    where TEndpoint : IEndpoint
{
    var validator = app.Services.GetRequiredService<Validator<TBody>>();
    var options = app.Services.GetRequiredService<IOptions<FluentEndpointsOptions>>().Value;
    var limits = new ValidationLimits
    {
        MaxErrors = options.MaxValidationErrors + 1,
        MaxDepth = options.MaxValidationDepth,
        MaxObjects = options.MaxValidatedObjects,
    };

    app
        .MapGroup(string.Empty)
        .AddEndpointFilter(async (context, next) =>
        {
            var result = await validator.ValidateAsync(
                context.GetArgument<TBody>(index),
                context.HttpContext.RequestServices,
                limits,
                context.HttpContext.RequestAborted);

            return result.IsValid ? await next(context) : TypedResults.ValidationProblem(result.ToDictionary());
        })
        .MapWithRdf(typeof(TEndpoint).Assembly, type => type == typeof(TEndpoint));
}

void WriteCold(string name, Counters from, Counters to)
{
    if (Sampler.Selects(options, name))
    {
        Sampler.WriteRow(
            Console.Out,
            name,
            Stopwatch.GetElapsedTime(from.Timestamp, to.Timestamp).TotalNanoseconds,
            to.Bytes - from.Bytes,
            to.JittedIlBytes - from.JittedIlBytes);
    }
}

readonly record struct Counters(long Timestamp, long Bytes, long JittedIlBytes)
{
    public static Counters Read()
        => new(
            Stopwatch.GetTimestamp(),
            GC.GetTotalAllocatedBytes(precise: true),
            JitInfo.GetCompiledILBytes(currentThread: true));
}
