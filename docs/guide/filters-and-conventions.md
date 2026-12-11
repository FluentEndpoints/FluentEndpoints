# Filters and conventions

The `Map` method of an endpoint declares its route, and what it returns lets you describe the endpoint further. This
page covers the conventions and filters that you chain onto a route, the attributes you can put on `Handle`, the order
in which a request meets binding, validation, filters and `Handle`, and where authorization belongs.

Blocks that show a whole file include its `using` directives. The other blocks assume a web project's implicit usings
plus `using FluentEndpoints;`.

## Conventions on a route

`IEndpointBuilder.Map` and the `MapGet`, `MapPut`, `MapPost`, `MapDelete` and `MapPatch` extensions return the
`RouteHandlerBuilder` of ASP.NET Core, so every convention of a minimal API applies to an endpoint:

```csharp
using FluentEndpoints;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Shop.Endpoints.Catalog;

sealed record Item(string Name);

sealed class AuditFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        context.HttpContext.Response.Headers["X-Audit"] = "ran";

        return await next(context);
    }
}

sealed class Create : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapPost("/items")
            .Produces<Item>(201)
            .WithSummary("Creates an item")
            .RequireAuthorization("Admin")
            .AddEndpointFilter<AuditFilter>()
            .DisableAntiforgery();

    public Created<Item> Handle(Item item) => TypedResults.Created($"/items/{item.Name}", item);
}
```

Conventions for a whole selection of endpoints go on the result of `MapFluentEndpoints`, as described in
[Selectors and groups](selectors-and-groups.md).

## Attributes on `Handle`

An attribute on `Handle` becomes metadata of the endpoint, as it does on the handler of a minimal API:

```csharp
using FluentEndpoints;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Shop.Endpoints.Catalog;

sealed class Archive : IEndpoint
{
    public static void Map(IEndpointBuilder builder) => builder.MapDelete("/items/{id}");

    [Authorize(Roles = "Admin")]
    [Tags("items")]
    [EndpointSummary("Archives an item")]
    public NoContent Handle(int id) => TypedResults.NoContent();
}
```

The authorization middleware, the OpenAPI document and the other readers of endpoint metadata see `[Authorize]`,
`[Tags]` and `[EndpointSummary]` of this endpoint.

Apart from the [added 400](openapi.md#the-added-400), the metadata inferred from `Handle` is a minimal API's: `Accepts`
for a body or files, `Produces` from the return type, `IParameterBindingMetadata` for every parameter and
`[AsParameters]` member, antiforgery metadata for files, and the static `IEndpointMetadataProvider` and
`IEndpointParameterMetadataProvider` calls of the parameter and return types.

## Filters

An endpoint filter is an `IEndpointFilter`, added with `AddEndpointFilter<T>()` or with a lambda:

```csharp
using FluentEndpoints;
using FluentEndpoints.Validation;

namespace Shop.Endpoints.Widgets;

sealed record Widget(string Name);

sealed class WidgetValidator : Validator<Widget>
{
    public WidgetValidator()
        => RuleFor(x => x.Name)
            .NotEmpty();
}

sealed class MoveFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var id = context.GetArgument<int>(0);
        var widget = context.GetArgument<Widget>(1);
        context.HttpContext.Response.Headers["X-Move"] = $"{id} {widget.Name}";

        return await next(context);
    }
}

sealed class Move : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapPut("/widgets/{id}")
            .AddEndpointFilter<MoveFilter>();

    public string Handle(int id, Widget widget) => $"moved {id} {widget.Name}";
}

sealed class Rename : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapPatch("/widgets/{id}")
            .AddEndpointFilter(async (context, next) =>
            {
                context.HttpContext.Response.Headers["X-Rename"] = "ran";

                return await next(context);
            });

    public string Handle(int id, Widget widget) => $"renamed {id} {widget.Name}";
}
```

A filter sees the arguments of `Handle`, already bound and validated, in the order of its parameters: argument 0 of
`Move` is `id` and argument 1 is the `Widget`. A request for it shows that:

```text
$ curl -i -X PUT --json '{"name":"gear"}' http://127.0.0.1:5210/widgets/7
HTTP/1.1 200 OK
Content-Type: text/plain; charset=utf-8
Transfer-Encoding: chunked
X-Move: 7 gear

moved 7 gear
```

A filter factory, added with `AddEndpointFilterFactory`, receives the `MethodInfo` of `Handle` and runs once, when the
endpoint is built.

## What a request meets, in order

For each request:

1. Every parameter of `Handle` is bound. A value that cannot be bound is collected as an error; a malformed request,
   such as a body of the wrong content type, ends with its own status (415 for that one).
2. If binding found errors, the answer is a 400.
3. Every parameter that has a validator is validated, and the errors of all of them merge into one 400.
4. The filters run, from the first one added to the last. Inside them, right before `Handle`, the endpoint is created.
5. `Handle` runs and its result is written.

A filter therefore sees only values that were bound and validated, and **filters do not run when binding or validation
fails**. The 400 already has its body. Here the same endpoint as above receives an `id` that is not a number, and a
widget with an empty name; neither answer carries the `X-Move` header that the filter would have added:

```text
$ curl -i -X PUT --json '{"name":"gear"}' http://127.0.0.1:5210/widgets/x
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json
Transfer-Encoding: chunked

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": { "id": ["The value is not valid for 'id'."] },
  "errorCodes": { "id": ["Invalid"] }
}
```

```text
$ curl -i -X PUT --json '{"name":""}' http://127.0.0.1:5210/widgets/7
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json
Transfer-Encoding: chunked

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": { "name": ["'Name' must not be empty."] },
  "errorCodes": { "name": ["NotEmpty"] }
}
```

(The bodies are indented here; `curl` prints each on one line. The first message is the generic one, because binding
error details are shown only in the Development environment unless `FluentEndpointsOptions.IncludeBindingErrorDetails`
says otherwise.)

An endpoint is a transient service that the request resolves from dependency injection. It is created in step 4, right
before `Handle`, so a request that fails binding or validation, or that a filter answers on its own, never creates the
endpoint and never pays for the services its constructor asks for. A disposable endpoint is disposed with the request
scope.

## Authorization

Validation runs before filters, so a filter is the wrong place to authorize. A client that a filter would turn away with
a 403 still gets the 400 of an invalid body first, and with it the validator's messages. The endpoint of this example
rejects clients without an `X-Admin` header in a filter:

```csharp
using FluentEndpoints;

namespace Shop.Endpoints.Widgets;

sealed class AdminOnlyFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
        => context.HttpContext.Request.Headers.ContainsKey("X-Admin")
            ? await next(context)
            : Results.StatusCode(StatusCodes.Status403Forbidden);
}

sealed class Create : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapPost("/widgets")
            .AddEndpointFilter<AdminOnlyFilter>();

    public string Handle(Widget widget) => $"created {widget.Name}";
}
```

A client without the header learns what is wrong with its body before it learns that it may not call the endpoint:

```text
$ curl -i --json '{"name":""}' http://127.0.0.1:5210/widgets
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json
Transfer-Encoding: chunked

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": { "name": ["'Name' must not be empty."] },
  "errorCodes": { "name": ["NotEmpty"] }
}
```

Only a valid body reaches the filter, and gets the 403:

```text
$ curl -i --json '{"name":"gear"}' http://127.0.0.1:5210/widgets
HTTP/1.1 403 Forbidden
Content-Length: 0

```

Put authorization where it runs before the endpoint: `RequireAuthorization` on the route, `[Authorize]` on `Handle`, or
middleware. The authorization middleware answers before the generated request delegate binds anything, so an anonymous
client gets the same 401 for a valid and for an invalid body. The application of these examples registers an
authentication scheme named `Header`, which authenticates a request that carries an `X-User` header;
`RequireAuthorization` without a scheme cannot challenge:

```csharp
using FluentEndpoints;
using FluentEndpoints.Validation;

namespace Shop.Endpoints.Secure;

sealed record Note(string Text);

sealed class NoteValidator : Validator<Note>
{
    public NoteValidator()
        => RuleFor(x => x.Text)
            .NotEmpty();
}

sealed class ByConvention : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapPost("/secure/convention")
            .RequireAuthorization();

    public string Handle(Note note) => $"saved {note.Text}";
}
```

```text
$ curl -i --json '{"text":""}' http://127.0.0.1:5210/secure/convention
HTTP/1.1 401 Unauthorized
Content-Length: 0

```

An authenticated client then meets validation as usual and gets the 400 for the empty text. An anonymous client gets the
same 401 when `[Authorize]` sits on `Handle` instead of the convention.

## Validation conventions

`DisableValidation()` turns validation off for the endpoints it is called on, and it composes on a selection or a group
like any other convention:

```csharp
app.MapFluentEndpoints(x => x.Widgets).DisableValidation();
```

A validator choice is different. `AddValidation<TValidator>()` picks the validator for the parameter that it validates,
so it belongs to one endpoint, in its `Map`. Called on a selection or a group, it applies to every endpoint in it, and
fails for each one that has no parameter of the validated type:

```csharp
app.MapFluentEndpoints(x => x.Catalog).AddValidation<WidgetValidator>();
```

ASP.NET Core builds the endpoints when it first needs them, usually at the first request, or when code reads the
`EndpointDataSource`. The check throws while the endpoint is built, so building the endpoints of the application fails
as a whole, and no endpoint is routed until the choice is moved:

```text
System.InvalidOperationException: 'Shop.Endpoints.Widgets.WidgetValidator' chosen with AddValidation<TValidator>()
validates no parameter of this endpoint. A choice applies to one endpoint: call AddValidation on the endpoint that takes
the validated type, not on a group.
```

(The exception message is one line; it is wrapped here, as the JSON bodies above are indented.)
