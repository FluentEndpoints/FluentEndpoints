# OpenAPI

FluentEndpoints endpoints appear in the OpenAPI document that `Microsoft.AspNetCore.OpenApi` builds, next to plain
`Map*` endpoints. An operation of an endpoint is what ASP.NET Core documents for a minimal API handler with the same
parameters, return type, name and conventions, except for the added 400, the endpoint's own 400 bodies written next
to it, and `errorCodes`. This page covers what the library adds to the document, the order of the paths, and what the
document does not say.

The blocks of this page assume a web project's implicit usings plus these usings:

```csharp
using FluentEndpoints;
using FluentEndpoints.Validation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
```

Blocks with statements continue the program below, where `builder` is the `WebApplicationBuilder` and `app` is the
`WebApplication`. The endpoints of the examples live in the namespaces `Shop.Endpoints.Orders`,
`Shop.Endpoints.Admin` and `Shop.Endpoints.Files`. The program maps the first two; the `Files` endpoint of
[Protocol errors](#protocol-errors) is mapped with `app.MapFluentEndpoints(x => x.Files)` in an application of its own.

The fragments of the document come from a running application's `/openapi/v1.json`. The document is shown indented, and
the fragments keep only the `400` response under discussion.

## Setup

An application that calls `AddOpenApi()` references `Microsoft.AspNetCore.OpenApi` itself:

```xml
<PackageReference Include="Microsoft.AspNetCore.OpenApi" Version="11.0.0" />
```

Without the reference, the package's source generator reaches the application through FluentEndpoints, but the build
property it needs does not, and the build of such an application fails (the message is wrapped here):

```text
error CS9137: The 'interceptors' feature is not enabled in this namespace. Add
'<InterceptorsNamespaces>$(InterceptorsNamespaces);Microsoft.AspNetCore.OpenApi.Generated</InterceptorsNamespaces>' to
your project.
```

Nothing else is needed. `AddFluentEndpoints()` registers what the document needs (see
[The transformer](#the-transformer)), in either order with `AddOpenApi()`. The program:

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddOpenApi()
    .AddFluentEndpoints();

var app = builder.Build();

app.MapGet("/health", () => "ok");
app.MapFluentEndpoints(x => x.Orders);
app.MapGet("/version", () => "1.0");
app.MapFluentEndpoints(x => x.Admin);
app.MapOpenApi();

app.Run();
```

The endpoints of `Shop.Endpoints.Orders` for the examples below:

```csharp
sealed record Order(int Id, string Customer);

sealed record NewOrder(string Customer);

sealed record ErrorBody(string Message);

sealed class NewOrderValidator : Validator<NewOrder>
{
    public NewOrderValidator()
        => RuleFor(x => x.Customer)
            .NotEmpty();
}

sealed class GetOrder : IEndpoint
{
    public static void Map(IEndpointBuilder builder) => builder.MapGet("/orders/{id:int}");

    public Order Handle(int id) => new(id, "ada");
}

sealed class CreateOrder : IEndpoint
{
    public static void Map(IEndpointBuilder builder) => builder.MapPost("/orders");

    public Order Handle(NewOrder order) => new(1, order.Customer);
}

sealed class RejectOrder : IEndpoint
{
    public static void Map(IEndpointBuilder builder) => builder.MapPost("/orders/{id:int}/reject");

    public Results<NoContent, BadRequest<ErrorBody>> Handle(int id)
        => id > 0 ? TypedResults.NoContent() : TypedResults.BadRequest(new ErrorBody("Bad id"));
}

sealed class ReopenOrder : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapPost("/orders/{id:int}/reopen")
            .ProducesProblem(StatusCodes.Status400BadRequest);

    public Order Handle(int id) => new(id, "ada");
}
```

And the endpoint of `Shop.Endpoints.Admin`:

```csharp
sealed class Ping : IEndpoint
{
    public static void Map(IEndpointBuilder builder) => builder.MapGet("/admin/ping");

    public string Handle() => "pong";
}
```

## The added 400

An endpoint with a parameter that comes from the request, such as a route value, a query value, a header or a body,
can answer `400`, because binding and validation can fail. The generated code adds a `ProducesResponseTypeMetadata` for
it to the endpoint, a `400` with an `HttpValidationProblemDetails` body as `application/problem+json`, which is what the
request delegate answers (see [Requests and responses](requests-and-responses.md#how-the-body-is-written)). ASP.NET
Core documents that metadata by itself. `GetOrder` reads a route value:

```json
"400": {
  "description": "Bad Request",
  "content": {
    "application/problem+json": {
      "schema": {
        "allOf": [
          {
            "$ref": "#/components/schemas/HttpValidationProblemDetails"
          },
          {
            "type": "object",
            "properties": {
              "errorCodes": {
                "type": "object",
                "additionalProperties": {
                  "type": "array",
                  "items": {
                    "type": [
                      "null",
                      "string"
                    ]
                  }
                }
              }
            }
          }
        ]
      }
    }
  }
}
```

An endpoint that takes nothing from the request has no `400` in the document, because its request delegate has nothing
to reject. `Ping` documents only its `200`. The special parameter types, such as `HttpContext`, `CancellationToken`,
`Stream` and `PipeReader`, bind without failing and add no `400` either.

A plain `Map*` endpoint keeps what ASP.NET Core documents for it. The library adds nothing to it.

### Error codes

The `errorCodes` member of the body is documented too, while `FluentEndpointsOptions.IncludeErrorCodes` is on, which is
the default. The schema is the `allOf` above: the `HttpValidationProblemDetails` component, which stays as ASP.NET Core
writes it, and an inline object with the optional `errorCodes`. The member is added to the `application/problem+json`
body of every FluentEndpoints endpoint's `400`, including one that you declare yourself, with
`ProducesValidationProblem()` on a group for example. A body of that type under another media type is left as it is.

With the option off, the member is gone from the response and from the document:

```csharp
builder.Services.Configure<FluentEndpointsOptions>(options => options.IncludeErrorCodes = false);
```

```json
"400": {
  "description": "Bad Request",
  "content": {
    "application/problem+json": {
      "schema": {
        "$ref": "#/components/schemas/HttpValidationProblemDetails"
      }
    }
  }
}
```

### Protocol errors

The request delegate writes the body of the added `400` of `GetOrder`. A few `400`s have none: an invalid
antiforgery token on a file endpoint, and a form that is missing or cannot be read, answer an empty body (see
[Protocol errors](requests-and-responses.md#protocol-errors)). The document lists the validation problem for such an
endpoint all the same. This endpoint takes a file:

```csharp
sealed class Import : IEndpoint
{
    public static void Map(IEndpointBuilder builder) => builder.MapPost("/files");

    public int Handle(IFormFile file) => (int)file.Length;
}
```

In an application that calls `AddAntiforgery()` and `UseAntiforgery()`, a request without a token answers:

```text
$ curl -i -F "file=@orders.csv" http://127.0.0.1:5219/files
HTTP/1.1 400 Bad Request
Content-Length: 0
```

while the `400` of `/files` in the document holds the same `allOf` schema as the added `400` of `GetOrder`.

## An endpoint's own 400

ASP.NET Core drops an attribute-declared `400` once produces metadata claims the status, so FluentEndpoints writes
every body that the endpoint declares for `400` into the response itself. `RejectOrder` returns
`BadRequest<ErrorBody>`, a JSON body, next to the validation problem, which is `application/problem+json`. Both media
types are listed:

```json
"400": {
  "description": "Bad Request",
  "content": {
    "application/json": {
      "schema": {
        "$ref": "#/components/schemas/ErrorBody"
      }
    },
    "application/problem+json": {
      "schema": {
        "allOf": [
          {
            "$ref": "#/components/schemas/HttpValidationProblemDetails"
          },
          {
            "type": "object",
            "properties": {
              "errorCodes": {
                "type": "object",
                "additionalProperties": {
                  "type": "array",
                  "items": {
                    "type": [
                      "null",
                      "string"
                    ]
                  }
                }
              }
            }
          }
        ]
      }
    }
  }
}
```

When bodies share a media type, the schema is an `anyOf` of them in the order of the endpoint metadata, where a
body declared on a group comes before the endpoint's own. `ReopenOrder` declares
`ProducesProblem(400)`, a `ProblemDetails` body as `application/problem+json`, and a validation problem is also a valid
`ProblemDetails`, which is why it is `anyOf` and not `oneOf`:

```json
"400": {
  "description": "Bad Request",
  "content": {
    "application/problem+json": {
      "schema": {
        "anyOf": [
          {
            "allOf": [
              {
                "$ref": "#/components/schemas/HttpValidationProblemDetails"
              },
              {
                "type": "object",
                "properties": {
                  "errorCodes": {
                    "type": "object",
                    "additionalProperties": {
                      "type": "array",
                      "items": {
                        "type": [
                          "null",
                          "string"
                        ]
                      }
                    }
                  }
                }
              }
            ]
          },
          {
            "$ref": "#/components/schemas/ProblemDetails"
          }
        ]
      }
    }
  }
}
```

The merge never adds a component to the document: ASP.NET Core runs operation transformers while later operations are
still being built, and an added component would change their schemas. A body that ASP.NET Core documented alone under
its media type keeps the schema ASP.NET Core wrote for it, references to nested types included. Any other body refers
to a schema component that the document already holds when it reaches the operation, and is written inline otherwise.

Known limitation: a collection or dictionary body that ASP.NET Core did not document alone under its media type has its
item type written inline, even where the document holds that type as a component.

## Operation ids

The `operationId` of an operation is the name of its endpoint: `GetOrder`, `CreateOrder`, `Ping`. The names, and what
happens when two endpoints have the same one, are in [Selectors and groups](selectors-and-groups.md#endpoint-names).

## The order of the paths

The document lists the paths in the order of the application's endpoint data sources, and not in the order of the
`Map*` calls. The `Map*` calls that you make on the `WebApplication` itself all add to one data source, which the
first of them creates. `MapFluentEndpoints` adds a group of its own, at the time it is called. `MapOpenApi()` is a
plain `Map*` call too. A selection that is mapped before the first plain endpoint comes before all of them. One that
is mapped after it comes after every plain endpoint, wherever the plain endpoints are mapped. In this program
`/health` is the first plain endpoint, so `/health` and `/version` come before everything that `MapFluentEndpoints`
maps, although `/version` is mapped between the two selections:

```text
/health, /version, /orders, /orders/{id}, /orders/{id}/reject, /orders/{id}/reopen, /admin/ping
```

To keep a plain endpoint in place, map it inside a `MapGroup(string.Empty)` of its own at the position that you want.
The group is a data source that is added where the group is created, and it adds no prefix:

```csharp
app.MapGet("/health", () => "ok");
app.MapFluentEndpoints(x => x.Orders);
app.MapGroup(string.Empty).MapGet("/version", () => "1.0");
app.MapFluentEndpoints(x => x.Admin);
```

The paths come out as:

```text
/health, /orders, /orders/{id}, /orders/{id}/reject, /orders/{id}/reopen, /version, /admin/ping
```

`/health` needs no group: it is the first endpoint of the application, so it is first in either program.

## The transformer

The `400` itself is endpoint metadata. An OpenAPI operation transformer completes the document. It adds `errorCodes`
to the validation problem, merges an endpoint's own `400` into the response, and decides whether a schema is a
reference or inline. Every project's `AddFluentEndpoints()` registers the transformer among the application's
services, as one `IConfigureOptions<OpenApiOptions>` that is added only when it is not there yet, so several projects
register it once. When ASP.NET Core builds the options of a document, the transformer adds
itself to them. That covers every document of the application, `v1` and the ones added with `AddOpenApi("name")`, and
it does not matter whether `AddOpenApi()` or `AddFluentEndpoints()` is called first.

The transformer changes only operations whose `Handle` method belongs to an endpoint class. The operations of plain
endpoints are left as ASP.NET Core wrote them. There is nothing to register by hand.

## Native AOT

Under Native AOT, ASP.NET Core needs JSON metadata for the parameter types and the result types to build the schemas.
A type that is missing from the application's `JsonSerializerContext` makes `/openapi/v1.json` answer 500. See
[AOT](aot.md#openapi).

## What the document does not say

Validator rules do not appear in the schemas. `NewOrderValidator` demands a non-empty `Customer`, and the `NewOrder`
schema is the same with or without the validator:

```json
"NewOrder": {
  "required": [
    "customer"
  ],
  "type": "object",
  "properties": {
    "customer": {
      "type": "string"
    }
  }
}
```

There is no `minLength` in it. The `required` comes from the record's constructor parameter, not from `NotEmpty()`, and
it stays when the property is `string?`. The validation library can describe the rules that hold for every input a
validator accepts (`Validator<T>.Describe()`), but nothing in FluentEndpoints reads that description into the document.
