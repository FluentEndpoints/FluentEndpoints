# Native AOT and startup

FluentEndpoints runs in a Native AOT application, and a build with `PublishAot` reports no trim or AOT warning from it.
This page covers what the library does and does not do at run time, the `JsonSerializerContext` an AOT application
needs, what happens when a type is missing from it, and what to do about the first request in an application that is
not published as Native AOT.

The blocks of this page assume a web project's implicit usings plus these usings:

```csharp
using System.IO.Pipelines;
using System.Text.Json;
using System.Text.Json.Serialization;
using FluentEndpoints;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Primitives;
```

## Publish

Turn on `PublishAot` in the project file, as for any ASP.NET Core application:

```xml
<PropertyGroup>
  <PublishAot>true</PublishAot>
</PropertyGroup>
```

The source generator writes the request delegate of each endpoint, so no reflection runs while a request is handled,
neither in the generated code nor in the helpers of FluentEndpoints that it calls. The repository checks this with a
Native AOT test application, `tests/FluentEndpoints.Aot.TestApp`: it is published with no `warning IL` line, and a
script sends it requests that cover every kind of parameter and result, validation, filters and the OpenAPI document.

Reflection appears in three places. The first two work when the endpoint is mapped and when it is built, not per
request, and the third is the only one a request meets:

- When `MapFluentEndpoints()` maps an endpoint, the generated code takes `Handle`'s `MethodInfo` with
  `typeof(Endpoint).GetMethod("Handle", ...)`, a constant name on a known type.
- When ASP.NET Core builds the endpoint, the generated code takes the `ParameterInfo` objects from that `MethodInfo`.
  ASP.NET Core's metadata model and `BindAsync(HttpContext, ParameterInfo)` need them. For a parameter marked
  `[AsParameters]`, it also looks up the properties of that type with `typeof(T).GetProperty(...)`, and its constructor
  with `typeof(T).GetConstructor(...)` when the type is bound through one. Dependency injection also resolves the
  endpoint's validators then and constructs any it has not created yet, with their dependencies: once per endpoint
  build at most, never per request.
- Dependency injection creates the endpoint, as the next section says.

The trimmer can analyze the first two lookups, and they produce no warnings.

## How an endpoint is created

An endpoint is a transient service. `AddFluentEndpoints()` registers it, and the generated request delegate resolves it
from the request's services on every request. Under Native AOT, dependency injection calls its constructor through
reflection. That is the only place where a request meets reflection, and the constructor parameters (services, keyed
services, scoped services) work as they do in any other class resolved from dependency injection.

Generated factories that would replace this call were measured and rejected: about 15 ns faster per request under
Native AOT, and 7 to 10 ns slower under the JIT. Transient was chosen over scoped by measurement too, and an endpoint
without dependencies is resolved like any other: creating it with `new()` needed special cases in the endpoint rules,
and production endpoints have dependencies.

## The JSON context

Native AOT cannot serialize through reflection, so the application lists the types it reads and writes in a
`JsonSerializerContext` and puts that context first in the chain of resolvers of the HTTP JSON options. Every type that
an endpoint takes from a body or returns as JSON belongs in it, together with the collections of those types:

```csharp
sealed record Order(int Id, string Customer);

sealed record NewOrder(string Customer);

sealed class GetOrder : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/orders/{id:int}");

    public Ok<Order> Handle(int id) => TypedResults.Ok(new Order(id, "Contoso"));
}

sealed class CreateOrder : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/orders");

    public Ok<Order> Handle(NewOrder order) => TypedResults.Ok(new Order(1, order.Customer));
}

sealed class ListOrders : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapGet("/orders");

    public Ok<Order[]> Handle() => TypedResults.Ok<Order[]>([]);
}

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(Order))]
[JsonSerializable(typeof(Order[]))]
[JsonSerializable(typeof(NewOrder))]
sealed partial class ShopJsonContext : JsonSerializerContext;
```

The program inserts the context and adds FluentEndpoints, as `tests/FluentEndpoints.Aot.TestApp/Program.cs` does:

```csharp
var builder = WebApplication.CreateSlimBuilder(args);

builder.Services
    .ConfigureHttpJsonOptions(options =>
        options.SerializerOptions.TypeInfoResolverChain.Insert(0, ShopJsonContext.Default))
    .AddFluentEndpoints();

var app = builder.Build();

app.MapFluentEndpoints();

app.Run();
```

`AddFluentEndpoints()` appends the contract of the 400 response, `HttpValidationProblemDetails` with the
`errorCodes` extension, to the end of that chain. The contract serves the two paths that go through ASP.NET Core's
JSON serialization: the body written through `IProblemDetailsService`, and the schema of the 400 response in the OpenAPI
document. The application's own resolvers keep precedence, so the application adds nothing for it.

### The 400 body needs no setup

A binding or validation error answers 400 with a `ValidationProblem` body. The body does not depend on
`AddProblemDetails()`: without `IProblemDetailsService`, FluentEndpoints writes the `application/problem+json` body
itself, and it needs no JSON contract. The test application never calls `AddProblemDetails()`, and its smoke script
checks the 400 body of a validation error and of malformed JSON.

## A missing type

A type that an endpoint binds from the body or returns as JSON, and that the context does not list, fails when
ASP.NET Core builds the endpoint. ASP.NET Core builds the endpoints when it first needs the endpoint table, which is
usually the first request. The build of the application succeeds, and a request answers 500.

The message comes from a copy of the test application, published in Docker with `Address`, the body of its
`PUT /addresses` endpoint, removed from `AotJsonContext`. The first request, a `GET /addresses`, answered 500 and the
application logged this exception (wrapped here). The `GET` reached the failure although the endpoint serves only `PUT`,
because the whole table is built at that first request:

```text
System.NotSupportedException: JsonTypeInfo metadata for type
'FluentEndpoints.Aot.TestApp.Endpoints.Address' was not provided by TypeInfoResolver of type
'[Microsoft.AspNetCore.OpenApi.OpenApiJsonSchemaContext, FluentEndpoints.Aot.TestApp.AotJsonContext,
FluentEndpoints.Generated.ProblemJsonContext]'. If using source generation, ensure that all root types passed to the
serializer have been annotated with 'JsonSerializableAttribute', along with any types that might be serialized
polymorphically.
```

The names are those of the test application. `AddOpenApi()` inserts its own context at the start of the chain, and the
test application calls it after configuring the JSON options, which is why `OpenApiJsonSchemaContext` comes before the
application's. The fix is a `[JsonSerializable]` attribute for the named type on the application's context.

ASP.NET Core builds the endpoints of the application together, so the missing type did not stay with its own route: in
the same run, `GET /openapi/v1.json` answered 500 with the same exception. Send requests to a published AOT
application before releasing it, or keep a smoke script like the test application's, because the build alone does not
catch a missing type.

## OpenAPI

With `AddOpenApi()`, ASP.NET Core also needs JSON metadata to build the schemas of the document, for the parameter types
and the result types that it describes and that are not bodies. That is a requirement of ASP.NET Core for every AOT
application, not of FluentEndpoints. The context of the test application, which maps an endpoint for each kind of
parameter, registers these besides its body, result and group types and its enum:

```csharp
[JsonSerializable(typeof(int))]
[JsonSerializable(typeof(int?))]
[JsonSerializable(typeof(int[]))]
[JsonSerializable(typeof(DateOnly))]
[JsonSerializable(typeof(Uri))]
[JsonSerializable(typeof(StringValues))]
[JsonSerializable(typeof(IFormFile))]
[JsonSerializable(typeof(IFormFileCollection))]
[JsonSerializable(typeof(Stream))]
[JsonSerializable(typeof(PipeReader))]
```

The list is what the test application registers, not a minimal or a complete set: some parameter types of that
application, such as its custom parsable and bindable types, are not registered, and its document is still built. What
the run verified is the effect of a missing type. A type that the document needs and the context lacks does not stop
the endpoints: it makes `/openapi/v1.json` answer 500. In a copy of the test application with `int[]` removed from its
context, `GET /tags` (an endpoint with an `int[]` query parameter) answered 200, and `GET /openapi/v1.json` answered
500 with this exception (wrapped here):

```text
System.NotSupportedException: JsonTypeInfo metadata for type 'System.Int32[]' was not provided by TypeInfoResolver of
type 'System.Text.Json.Serialization.Metadata.JsonTypeInfoResolverWithAddedModifiers'. If using source generation,
ensure that all root types passed to the serializer have been annotated with 'JsonSerializableAttribute', along with
any types that might be serialized polymorphically.
```

The types of the problem details bodies are not on this list, because `AddFluentEndpoints()` supplies them. See
[OpenAPI](openapi.md) for the document itself.

## Startup

The first requests pay for the code they run, once, and later requests do not pay it. There are two costs:

- The first request builds the whole endpoint table, and the JIT compiles the generated `PopulateMetadata` and
  `CreateRequestDelegate` methods of every endpoint.
- The first request to each endpoint then JIT-compiles the body of that endpoint's request delegate, together with the
  FluentEndpoints helpers it calls, which are shipped as IL.

Two things remove them:

- In an application that is not published as Native AOT, `<PublishReadyToRun>true</PublishReadyToRun>` compiles the code
  ahead of time into the assemblies, and so removes most of those costs. It matters most for a large application with
  many endpoints, where the first requests to each endpoint add up. It makes the published files larger.
- A Native AOT application has no JIT, so the first request to an endpoint pays no compilation.

The size of the gain depends on the application, so this page gives no numbers. Measure the first request of a
published application, cold, with and without the property, before relying on it.
