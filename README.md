# FluentEndpoints

**Source-generated, class-based endpoints for ASP.NET Core: Native AOT and trimming without warnings, validation inside
the request delegate.**

FluentEndpoints is a .NET 11 library for ASP.NET Core in which every endpoint is its own class: a static `Map` declares
the route, and an instance `Handle` handles the request. A source generator writes each endpoint's request delegate at
build time, in place of ASP.NET Core's reflection-based `RequestDelegateFactory`, so the application publishes with
Native AOT, and a request meets reflection only where dependency injection constructs the endpoint. Analyzers turn
what the generator cannot generate into build errors. `FluentEndpoints.Validation` adds validators with a fluent rule
API, which the generated delegate runs before the endpoint is created.

## Packages

| Package                      | What it holds                                                                     |
|------------------------------|-----------------------------------------------------------------------------------|
| `FluentEndpoints`            | `IEndpoint`, the source generator, the rules `FE0001` to `FE0016` and code fixes  |
| `FluentEndpoints.Validation` | validators, free of ASP.NET Core; the rules `FE1001` to `FE1006` and a code fix   |

## Requirements and install

- .NET 11 and ASP.NET Core.
- The .NET SDK 11.0.100 or later. A compiler older than Roslyn 5.12, such as an older `Microsoft.Net.Compilers.Toolset`
  package or `RoslynCompilerType=Framework`, loads neither the generator nor the analyzers, and the build fails with
  CS1061 on `AddFluentEndpoints` and `MapFluentEndpoints`; see [Requirements][requirements].

```shell
dotnet add package FluentEndpoints
dotnet add package FluentEndpoints.Validation
```

## Quick start

An endpoint and the validator of its body:

```csharp
using FluentEndpoints;
using FluentEndpoints.Validation;

namespace Shop.Endpoints;

sealed record NewProduct(string Name, decimal Price);

sealed class NewProductValidator : Validator<NewProduct>
{
    public NewProductValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MaxLength(100);
        RuleFor(x => x.Price).GreaterThan(0);
    }
}

sealed class CreateProduct : IEndpoint
{
    public static void Map(IEndpointBuilder builder) => builder.MapPost("/api/products");

    public string Handle(NewProduct product) => $"Created {product.Name}";
}
```

`Program.cs` registers and maps the endpoints of the project with two methods that the generator writes:

```csharp
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddFluentEndpoints();

var app = builder.Build();
app.MapFluentEndpoints();
app.Run();
```

A body that breaks the rules gets a 400, and the endpoint is not created. Against the application in Development, with
the `Date` and `Server` headers left out and the body indented:

```text
$ curl -i --json '{"name":"","price":0}' http://127.0.0.1:5221/api/products
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json
Transfer-Encoding: chunked

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "name": ["'Name' must not be empty."],
    "price": ["'Price' must be greater than 0."]
  },
  "errorCodes": {
    "name": ["NotEmpty"],
    "price": ["GreaterThan"]
  }
}
```

A runnable application with a validated endpoint, under Aspire, is in [`samples/`][samples].

## What you get

- **Generated request delegates.** Binding and results follow minimal APIs. A request that does not bind gets a 400
  validation problem that names the field, where minimal APIs answer an empty 400 outside Development, unless
  System.Text.Json rejects the body and `AddProblemDetails()` is registered. No reflection runs while a request is
  handled, except where dependency injection constructs the endpoint. A Native AOT publish reports no trim or AOT
  warning from FluentEndpoints.
- **Compile-time rules with code fixes.** An endpoint shape that the generator cannot generate is a build error with a
  rule id. Several rules come with a code fix, such as adding `Handle` or moving a service into the constructor.
- **Validation inside the delegate.** Validators run after binding and before filters, with the request's services,
  and the endpoint is created only for a valid request. A message is built only when its rule fails, an
  `IValidationMessageProvider` can translate it, and the 400 lists each message's code in `errorCodes`.
- **OpenAPI 400s.** An endpoint that can reject a request documents its 400, `errorCodes` included.
- **The minimal API pipeline.** Endpoints map into the same routing as minimal APIs: route groups, endpoint filters,
  conventions, authorization and OpenAPI apply to them, and both kinds of endpoint live in one application. Where
  they behave otherwise is listed in [Differences from minimal APIs][differences].

FluentEndpoints validates with its own library rather than with ASP.NET Core's `AddValidation()` from
`Microsoft.Extensions.Validation`. Microsoft's generator does not find a type that only a `Handle` takes unless the
type is marked `[ValidatableType]`, so, unmarked, its DataAnnotations do not run, while attributes on the `Handle`
parameters still do: an endpoint can end up validated by half. Microsoft's filter also wraps every endpoint whose
`Handle` takes a complex type or an attributed parameter. A call to `AddValidation()` in a project with endpoints is
warning `FE0016`; see [ASP.NET Core's validation alongside][ms].

## Validation without endpoints

`FluentEndpoints.Validation` needs neither ASP.NET Core nor dependency injection:

```csharp
var result = await new NewProductValidator().ValidateAsync(new NewProduct("", 0));

foreach (var error in result.Errors)
{
    Console.WriteLine($"{error.Path}: {error.Message} ({error.ErrorCode})");
}
```

```text
Name: 'Name' must not be empty. (NotEmpty)
Price: 'Price' must be greater than 0. (GreaterThan)
```

## Documentation

| Page                                                | Covers                                                        |
|-----------------------------------------------------|---------------------------------------------------------------|
| [Getting started][getting-started]                  | requirements, the first endpoint, the rules of an endpoint    |
| [Requests and responses][requests-and-responses]    | parameter binding, error responses, JSON strictness, results  |
| [Validation][validation]                            | validators, rules, messages, validation in endpoints          |
| [Filters and conventions][filters-and-conventions]  | conventions, filters, attributes on `Handle`, authorization   |
| [Selectors and groups][selectors-and-groups]        | mapping by namespace, prefixes, endpoint names                |
| [OpenAPI][openapi]                                  | what FluentEndpoints adds to the OpenAPI document             |
| [Projects and tests][projects-and-tests]            | which projects run the generator, modules, tests              |
| [Native AOT and startup][aot]                       | publishing with Native AOT, the JSON context, first requests  |
| [Diagnostics][diagnostics]                          | every rule, with an example                                   |

## License

FluentEndpoints is licensed under the [MIT license][license].

[requirements]: https://github.com/FluentEndpoints/FluentEndpoints/blob/main/docs/guide/getting-started.md#requirements
[ms]: https://github.com/FluentEndpoints/FluentEndpoints/blob/main/docs/guide/validation.md#aspnet-cores-validation-alongside
[getting-started]: https://github.com/FluentEndpoints/FluentEndpoints/blob/main/docs/guide/getting-started.md
[requests-and-responses]: https://github.com/FluentEndpoints/FluentEndpoints/blob/main/docs/guide/requests-and-responses.md
[differences]: https://github.com/FluentEndpoints/FluentEndpoints/blob/main/docs/guide/requests-and-responses.md#differences-from-minimal-apis
[validation]: https://github.com/FluentEndpoints/FluentEndpoints/blob/main/docs/guide/validation.md
[filters-and-conventions]: https://github.com/FluentEndpoints/FluentEndpoints/blob/main/docs/guide/filters-and-conventions.md
[selectors-and-groups]: https://github.com/FluentEndpoints/FluentEndpoints/blob/main/docs/guide/selectors-and-groups.md
[openapi]: https://github.com/FluentEndpoints/FluentEndpoints/blob/main/docs/guide/openapi.md
[projects-and-tests]: https://github.com/FluentEndpoints/FluentEndpoints/blob/main/docs/guide/projects-and-tests.md
[aot]: https://github.com/FluentEndpoints/FluentEndpoints/blob/main/docs/guide/aot.md
[diagnostics]: https://github.com/FluentEndpoints/FluentEndpoints/blob/main/docs/guide/diagnostics.md
[license]: https://github.com/FluentEndpoints/FluentEndpoints/blob/main/LICENSE
[samples]: https://github.com/FluentEndpoints/FluentEndpoints/tree/main/samples
