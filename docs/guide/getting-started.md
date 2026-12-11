# Getting started

This page installs FluentEndpoints, writes and runs a first endpoint, and lists the rules that every endpoint follows.

The blocks of this page show whole files, `using` directives included, on top of a web project's implicit usings.

## Requirements

- .NET 11. Both packages target `net11.0`, and `FluentEndpoints` runs in an ASP.NET Core application.
- C# 14 or later; a `net11.0` project defaults to C# 15.
- The .NET SDK 11.0.100 or later. The source generator and the analyzers of both packages are built on Roslyn 5.12.0,
  the compiler of that SDK. A compiler older than Roslyn 5.12, such as an older `Microsoft.Net.Compilers.Toolset`
  package or `RoslynCompilerType=Framework`, loads neither the generator nor the analyzers, and the build fails with
  CS1061 on `AddFluentEndpoints` and `MapFluentEndpoints`.

Install SDK 11.0.100 or later; a `global.json` in the repository can require it.

## Install

Create a web project and add both packages. `FluentEndpoints.Validation` is optional; it brings the validators of
[Validation](validation.md). Keep both at the same version: they are released together, and the code the generator
writes calls both.

```shell
dotnet new web -n Shop
cd Shop
dotnet add package FluentEndpoints
dotnet add package FluentEndpoints.Validation
```

## The first endpoint

An endpoint is a class that implements `IEndpoint`. Its static `Map` declares the route, and its `Handle` method
handles the request. Add `Endpoints/Hello.cs`:

```csharp
using FluentEndpoints;

namespace Shop.Endpoints;

sealed class Hello : IEndpoint
{
    public static void Map(IEndpointBuilder builder) => builder.MapGet("/api/hello/{name}");

    public string Handle(string name) => $"Hello, {name}!";
}
```

Replace `Program.cs`:

```csharp
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddFluentEndpoints();

var app = builder.Build();
app.MapFluentEndpoints();
app.Run();
```

The source generator writes `AddFluentEndpoints()` and `MapFluentEndpoints()` into the project:
`AddFluentEndpoints()` registers its endpoints and validators, and `MapFluentEndpoints()` maps the endpoints. It also
writes a request delegate for each endpoint, which binds the parameters of `Handle`, calls it and writes its result.

`AddFluentEndpoints()` returns nothing, so it stands in a statement of its own or ends a chain. Microsoft's source
generators add a generated part to calls such as `AddOpenApi()`, `AddValidation()` and, in a trimmed or Native AOT
application, `Configure<TOptions>(IConfiguration)`, and no source generator sees the code another one writes: made on
the result of `AddFluentEndpoints()`, such a call would run without that part. With no result, it does not compile:

```text
error CS0023: Operator '.' cannot be applied to operand of type 'void'
```

Run the project with `dotnet run` and call the endpoint. The transcript comes from the application running in
Development on `127.0.0.1:5221`, with the `Date` and `Server` headers left out:

```text
$ curl -i http://127.0.0.1:5221/api/hello/Ada
HTTP/1.1 200 OK
Content-Type: text/plain; charset=utf-8
Transfer-Encoding: chunked

Hello, Ada!
```

## Endpoint rules

The analyzers check each rule below that names a rule id while you type, and a build that breaks one fails;
[Diagnostics](diagnostics.md) lists every rule. The rules without an id are up to you.

- An endpoint is a non-generic class or record class that the whole assembly can reach, not a private or file-local
  one ([FE0013](diagnostics.md#fe0013)).
- `Map` is static, and may be implemented explicitly (`static void IEndpoint.Map(IEndpointBuilder builder)`). It
  declares the route with `MapGet`, `MapPost`, `MapPut`, `MapDelete`, `MapPatch` or `Map(HttpMethod, pattern)`, and
  chains conventions onto it (see [Filters and conventions](filters-and-conventions.md)).
- The endpoint declares one `Handle` method, public, not static and not generic ([FE0001](diagnostics.md#fe0001) to
  [FE0003](diagnostics.md#fe0003)). Its parameters bind from the request as in a minimal API handler (see [Requests
  and responses](requests-and-responses.md)).
- Services reach the endpoint through its constructor, never through `Handle`. A `Handle` parameter marked
  `[FromServices]` is [FE0004](diagnostics.md#fe0004), and one of an interface, abstract class or delegate type is
  [FE0007](diagnostics.md#fe0007), but no rule reports a service of a concrete class type: it is taken for the body
  (see [What is not supported](requests-and-responses.md#what-is-not-supported)).
- Every endpoint is a transient service: `AddFluentEndpoints()` registers it, and each request resolves a new instance
  from the request's services, after binding and validation have succeeded. Under Native AOT, dependency injection
  calls the constructor through reflection (see [Native AOT](aot.md#how-an-endpoint-is-created)).
- An `async` `Handle` returns `Task` or `ValueTask`. An `async void` one is [FE0014](diagnostics.md#fe0014).
- An endpoint derived from another endpoint lists `IEndpoint` in its own base list. Otherwise the base's `Map` maps
  it, even when it declares a `new static Map`: both endpoints share the base's method and route, every request there
  answers 500 (`AmbiguousMatchException`), and the derived route is not mapped. No rule reports this.

An endpoint with a dependency and an asynchronous `Handle`:

```csharp
using FluentEndpoints;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Shop.Endpoints;

sealed record Product(int Id, string Name);

interface IProducts
{
    Task<Product?> FindAsync(int id, CancellationToken cancellationToken);
}

sealed class GetProduct(IProducts products) : IEndpoint
{
    public static void Map(IEndpointBuilder builder) => builder.MapGet("/api/products/{id:int}");

    public async Task<Results<Ok<Product>, NotFound>> Handle(int id, CancellationToken cancellationToken)
        => await products.FindAsync(id, cancellationToken) is { } product
            ? TypedResults.Ok(product)
            : TypedResults.NotFound();
}
```

`IProducts` is registered as usual, for example with `builder.Services.AddScoped<IProducts, Products>()`.

## Names

Every endpoint gets a name, the one `WithName` sets: the name of its class, unless another endpoint has that name
too. [Endpoint names](selectors-and-groups.md#endpoint-names) covers the rules, and [Selectors and
groups](selectors-and-groups.md) covers mapping a part of the endpoints, by namespace, under a prefix.

## Which projects run the generator

The generator runs in a project that references the `FluentEndpoints` package directly, and not in a project that gets
it through a project reference, such as a test project. The `EnableFluentEndpointsGenerator` property overrides that.
Each generating project gets its own `internal` `AddFluentEndpoints()` and `MapFluentEndpoints()`, which cover only its
own endpoints. [Projects and tests](projects-and-tests.md) covers modules and tests.

## Where to go next

- [Requests and responses](requests-and-responses.md): where parameters come from, the 400 a request that does not fit
  gets, and what a return value turns into.
- [Validation](validation.md): validators, and how endpoints run them.
- [Filters and conventions](filters-and-conventions.md): conventions, filters, attributes and authorization.
- [Selectors and groups](selectors-and-groups.md): mapping by namespace, prefixes and names.
- [OpenAPI](openapi.md): what FluentEndpoints adds to the OpenAPI document.
- [Projects and tests](projects-and-tests.md): modules, test projects and validators from other assemblies.
- [Native AOT and startup](aot.md): publishing with Native AOT.
- [Diagnostics](diagnostics.md): every rule, with an example.
