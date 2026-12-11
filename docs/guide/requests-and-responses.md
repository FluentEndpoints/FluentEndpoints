# Requests and responses

An endpoint receives a request through the parameters of its `Handle` method and answers with its return value. This
page covers where each parameter comes from, what the generated request delegate answers when a request does not fit
them, how to tell the JSON serializer to reject `null`, and what a return value turns into.

The blocks of this page assume a web project's implicit usings plus these usings:

```csharp
using FluentEndpoints;
using FluentEndpoints.Validation;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Text.Json.Serialization;
```

Blocks with statements call the `WebApplicationBuilder` of the application `builder`. Every endpoint of the examples
lives in the namespace `Shop.Endpoints`.

The transcripts come from a running application on `127.0.0.1:5210`, with the `Date` and `Server` headers and the
`traceId` member left out. `curl` prints each body on one line; the bodies are indented here, and a message that is
longer than a line is wrapped. Binding messages differ by environment (see [Error details](#error-details)), so each
transcript that shows one names its environment.

## Where a parameter comes from

Each `Handle` parameter has one source. The generator picks it at compile time, with the first rule below that fits:

| Rule | Parameter                                                                    | Source                      |
|------|------------------------------------------------------------------------------|-----------------------------|
| 1    | `[FromRoute]`, `[FromQuery]`, `[FromHeader]`, `[FromBody]`, `[AsParameters]` | the attribute               |
| 2    | `HttpContext`, `HttpRequest`, `HttpResponse`, `ClaimsPrincipal`              | the request itself          |
| 2    | `CancellationToken`                                                          | the request's cancellation  |
| 2    | `Stream`, `PipeReader`                                                       | the raw body                |
| 2    | `IFormFile`, `IFormFileCollection`                                           | the uploaded files          |
| 3    | a type that implements `IBindableFromHttpContext<T>`                         | its own `BindAsync`         |
| 4    | `string`, `Uri`, enums, `IParsable<T>` types (`Nullable<T>` too)             | route if named, else query  |
| 5    | `string[]`, `StringValues`, arrays of parsable types                         | the query                   |
| 6    | everything else                                                              | the JSON body               |

Rule 5 applies on GET, DELETE, HEAD, OPTIONS, TRACE and CONNECT; on other methods an array is a body.

Route, query and header values support arrays, optional and nullable parameters, and default values. This endpoint reads
a route value, an optional query value and a header:

```csharp
sealed record Order(int Id, string Customer);

sealed class GetOrder : IEndpoint
{
    public static void Map(IEndpointBuilder builder) => builder.MapGet("/orders/{id:int}");

    public Order Handle(
        int id,
        int? page,
        [FromHeader(Name = "X-Tenant")] string tenant)
        => new(id, $"{tenant}:{page}");
}
```

```text
$ curl -i -H 'X-Tenant: acme' 'http://127.0.0.1:5210/orders/7?page=2'
HTTP/1.1 200 OK
Content-Type: application/json; charset=utf-8
Transfer-Encoding: chunked

{"id":7,"customer":"acme:2"}
```

A `string` without an attribute is never the body: `Handle(string text)` reads `text` from the query, and
`[FromBody] string text` reads the body. An array reads the query on GET and the JSON body on POST, so
`Handle(string[] tags)` on a POST route takes `["a","b"]` as its body.

A complex type without an attribute is the JSON body. Whether a type is a service is never guessed, so a service
reaches an endpoint through its constructor (see [What is not supported](#what-is-not-supported)).

A body is required unless its parameter is nullable, has a default value, or is marked
`[FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)]`; a request without a body is then not an error. A reference
type declared where nullable annotations are disabled counts as nullable.

A C# union is a complex type too: `union Pet(Cat, Dog)` binds only from the JSON body, `[FromQuery]` on it is
[FE0008](diagnostics.md#fe0008), and a `Pet` that holds a `Cat` is written as the cat, `{"name":"Tom"}`. A union of
results, such as `union Answer(Ok<Order>, NotFound)`, is not a result: it is written as JSON with status 200, as in
minimal APIs. Which JSON a union reads is System.Text.Json's decision. Under the web defaults, which also read an `int`
from a string, `union Amount(int, string)` reads `5` and rejects every string, `"five"` included, as ambiguous, and a
union of two object types rejects every object until a custom type classifier is configured. The rejection is a JSON
error (see [Value errors](#value-errors)), `The request body is not valid.` outside Development, so a union that
System.Text.Json cannot read looks like a client error.

### Parsing your own types

A custom type binds from the route, the query or a header only when it implements `IParsable<T>`:

```csharp
readonly record struct Money(decimal Amount) : IParsable<Money>
{
    public static Money Parse(string s, IFormatProvider? provider) => new(decimal.Parse(s, provider));

    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out Money result)
    {
        var ok = decimal.TryParse(s, provider, out var amount);
        result = new(amount);
        return ok;
    }
}

sealed class Pay : IEndpoint
{
    public static void Map(IEndpointBuilder builder) => builder.MapGet("/pay");

    public string Handle(Money amount) => amount.Amount.ToString();
}
```

A value that `TryParse` rejects answers 400, with the key `amount`.

A type that needs more than one value of the request implements `IBindableFromHttpContext<T>`. Its `BindAsync` reads
the request, and a `null` result counts as a missing value:

```csharp
sealed class Tenant : IBindableFromHttpContext<Tenant>
{
    public required string Name { get; init; }

    public static ValueTask<Tenant?> BindAsync(HttpContext context, ParameterInfo parameter)
        => ValueTask.FromResult(
            context.Request.Headers.TryGetValue("X-Tenant", out var name)
                ? new Tenant { Name = name.ToString() }
                : null);
}

sealed class WhoAmI : IEndpoint
{
    public static void Map(IEndpointBuilder builder) => builder.MapGet("/whoami");

    public string Handle(Tenant tenant) => tenant.Name;
}
```

Custom types bind only through these two interfaces. A type that has a `TryParse` or `BindAsync` method of the right
shape without implementing the interface is [FE0008](diagnostics.md#fe0008), so the source of a parameter never
depends on a method that the interface does not promise.

`IBindableFromHttpContext<T>` requires a class, so a struct implements `IParsable<T>` or is wrapped in a class.
`BindAsync` may be implemented explicitly, and a base class counts only when it implements the interface for the
derived type, as `Base<T> : IBindableFromHttpContext<T>` does for `Derived : Base<Derived>`.

Framework types that minimal APIs bind through a `TryParse` method but that lack `IParsable<T>` are FE0008 too, so wrap
them in a type of your own: `System.Version`, `System.Net.NetworkInformation.PhysicalAddress` and the
`System.Net.Http.Headers.*HeaderValue` types. No framework value type is affected.

### Groups of parameters

`[AsParameters]` takes a class or a struct whose constructor parameters or settable members are each bound by the rules
above:

```csharp
sealed record ListQuery(
    [FromQuery(Name = "q")] string Query,
    [FromQuery] int Page = 1,
    [FromHeader(Name = "X-Debug")] bool Debug = false);

sealed class ListOrders : IEndpoint
{
    public static void Map(IEndpointBuilder builder) => builder.MapGet("/list");

    public string Handle([AsParameters] ListQuery query) => $"{query.Query} {query.Page} {query.Debug}";
}
```

The group is constructed after all its members bind, so a guard in its constructor never turns a bad request into an
exception. Groups do not nest, and a member's error key starts with its own request name, without a prefix; a
`[FromBody]` member's errors use the body's keys (see [Value errors](#value-errors)).

### Files

`IFormFile` and `IFormFileCollection` read a multipart form:

```csharp
sealed class Upload : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapPost("/files")
            .DisableAntiforgery();

    public string Handle(IFormFile file) => $"{file.FileName} {file.Length}";
}
```

An endpoint that takes files carries antiforgery metadata, as in minimal APIs. ASP.NET Core's endpoint middleware throws
for it when no antiforgery middleware runs, so a request to `/secure-files`, an endpoint like `Upload` without
`DisableAntiforgery()`, answers 500. In the Development environment the page of the exception says:

> Endpoint HTTP: POST /secure-files => Handle contains anti-forgery metadata, but a middleware was not found that
> supports anti-forgery.
> Configure your application startup by adding app.UseAntiforgery() in the application startup code. If there are calls
> to app.UseRouting() and app.UseEndpoints(...), the call to app.UseAntiforgery() must go between them. Calls to
> app.UseAntiforgery() must be placed after calls to app.UseAuthentication() and app.UseAuthorization().

and elsewhere the answer is empty (Production):

```text
$ curl -i -F "file=@notes.txt" http://127.0.0.1:5210/secure-files
HTTP/1.1 500 Internal Server Error
Content-Length: 0
```

There are two ways out. An API that no browser form posts to opts out with `DisableAntiforgery()`, and `/files` answers:

```text
$ curl -i -F "file=@notes.txt" http://127.0.0.1:5210/files
HTTP/1.1 200 OK
Content-Type: text/plain; charset=utf-8
Transfer-Encoding: chunked

notes.txt 6
```

A multipart request needs no CORS preflight, so an API that authenticates with cookies keeps antiforgery.

An application that serves forms calls `AddAntiforgery()` and `UseAntiforgery()` and sends its clients a token. A
request without a valid token then answers 400 with an empty body:

```text
$ curl -i -F "file=@notes.txt" http://127.0.0.1:5210/secure-files
HTTP/1.1 400 Bad Request
Content-Length: 0
```

## What is not supported

Where minimal APIs guess, FluentEndpoints stops the build, so a mistake shows in the IDE instead of in production.
[Diagnostics](diagnostics.md) lists every rule; these concern requests:

- **Services in `Handle`.** `[FromServices]` and `[FromKeyedServices]` on a parameter are
  [FE0004](diagnostics.md#fe0004), and a parameter of an interface, abstract class or delegate type without an attribute
  is [FE0007](diagnostics.md#fe0007), because the binder would read it from the body. Both have a code fix that moves
  the parameter to the constructor. Services reach an endpoint through its constructor.
- **Forms.** `[FromForm]` on anything but `IFormFile` and `IFormFileCollection`, and `IFormCollection`, are
  [FE0005](diagnostics.md#fe0005). Send other data as a JSON body.
- **Shape-based parsing and binding.** A `TryParse` or `BindAsync` method without its interface is
  [FE0008](diagnostics.md#fe0008).

FE0007 leaves out the types that a body can be: those that implement `IEnumerable`, the types of
`System.Text.Json` such as `JsonNode`, and the interfaces and abstract classes marked with an attribute of that
namespace, such as `[JsonPolymorphic]`. The compiler cannot tell that a class or a collection is a service either. An
`AppDb`, an `HttpClient` or an `IEnumerable<IHandler>` parameter compiles, and the request decides what happens.
On a POST route it is the JSON body, so a request without a body answers 400 with `A request body is required.`.
On a GET, DELETE, HEAD, OPTIONS, TRACE or CONNECT route a body is not allowed, and the same parameter fails when
ASP.NET Core builds the endpoints, which is usually the first request of the application, whatever route that request
asks for. The endpoint that fails is

```csharp
sealed class AppDb;

sealed class GetOrderWithDb : IEndpoint
{
    public static void Map(IEndpointBuilder builder) => builder.MapGet("/orders/{id:int}");

    public string Handle(int id, AppDb db) => "order";
}
```

and the request fails with this message, in the Development environment (a request to `/ping` of the same application,
which has no such parameter, gets the same answer):

```text
$ curl -i http://127.0.0.1:5210/orders/1
HTTP/1.1 500 Internal Server Error
Content-Type: text/plain; charset=utf-8
Transfer-Encoding: chunked

System.InvalidOperationException: Body was inferred but the method does not allow inferred body parameters.
Below is the list of parameters that we found:

Parameter           | Source
---------------------------------------------------------------------------------
id                  | Route (Inferred)
db                  | Body (Inferred)


Did you mean to inject the "Body (Inferred)" parameter(s) through the endpoint constructor or apply the [FromQuery],
[FromHeader] or [FromBody] attribute?
```

(The stack trace is left out, and the long last sentence is wrapped.) An `IEnumerable<IHandler>` parameter fails with
the same message, with `handlers` in the list. Take the service through the constructor.

A body is read through one parameter. [FE0006](diagnostics.md#fe0006) does not count arrays of parsable types such as
`int[]` and `string[]`, which are bodies off GET-like routes. An endpoint whose `Handle` takes two of them, or one and a
complex type, on a POST, PUT or PATCH route compiles and fails when the endpoints are built:

```csharp
sealed class Tag : IEndpoint
{
    public static void Map(IEndpointBuilder builder) => builder.MapPost("/tag");

    public string Handle(int[] ids, string[] tags) => "tagged";
}
```

The request fails with this message, in the Development environment (the stack trace is left out and the message is
wrapped):

```text
System.InvalidOperationException: The request body is read through more than one parameter: 'ids', 'tags'. An endpoint
has one body: mark the others with [FromQuery] or [FromHeader], and inject services through the endpoint constructor.
```

With `Handle(int[] ids, Item item)`, where `Item` is a record, the message names `'ids', 'item'`.

## Errors

A request that does not fit the parameters of `Handle` is answered by the generated delegate, and the endpoint is not
constructed. Binding and validation run first; the endpoint is created, from dependency injection, only when both
succeed.

### Value errors

A missing required value, a value that `TryParse` rejects, a body that is missing or malformed, a `BindAsync` that
returns `null` for a required parameter: each answers 400 with a `ValidationProblem` body. The keys are the names the
client uses: the name of the route value, query value or header (the attribute's `Name`, or else the parameter's), and
for a body the JSON names, with the serializer's naming policy and `[JsonPropertyName]` applied. The application's
`DictionaryKeyPolicy`, if it sets one, then converts each key (see [How the body is written](#how-the-body-is-written)).
A JSON error also follows a type's `[JsonNamingPolicy]`, which a validator's key does not (see
[Validation in endpoints](validation.md#validation-in-endpoints)).

A validator reports paths of CLR names (`Items[0].Quantity`), which the generated delegate translates. Under a JSON
body, each name takes the member's `[JsonPropertyName]` if the generator saw one, or else the serializer's naming
policy. The generator reads `[JsonPropertyName]` on the public and `[JsonInclude]` members of the body type and of every
type it reaches through members, collection elements and `[JsonDerivedType]` attributes. A name it does not know as
such a member takes the naming policy, and so does every name below it, even one renamed with `[JsonPropertyName]`: a
name that an `AddFailure` path invents, a non-public member without `[JsonInclude]`, a member of a `System` type, and a
member of a derived type that no `[JsonDerivedType]` names. A rename made by a contract modifier or a custom converter
is not seen either. A type's own member wins over a derived member of the same name, and between derived types that
share a member name the first listed `[JsonDerivedType]` decides its key and the names below it. A member of a generic
type is not followed when its type, or its element type for a collection, has a type argument that wraps one of the
type's type parameters (`Box<List<T>> Items`, `Node<Node<T>> Next`, `Box<(T, int)> Pair`, or `Box<T?> Item` for a
struct `T`, in a type with the parameter `T`), so the names below it take the naming policy; `Box<T>`, `List<Box<T>>`
and `Box<List<Order>>` are followed. The same holds for the element type a generic collection class declares: the
elements of `Batch<T> : List<Box<List<T>>>` are not followed, those of `Paged<T> : List<Box<T>>` are. Outside the
body, a key is the request name followed by the validator's CLR path, even when the type has `[JsonPropertyName]`:
`grades[1].Value` for a query parameter, `Grades[1].Value` for an `[AsParameters]` member bound from the query. A
group's path that starts with an index is kept as written.

A missing header (the message is the same in every environment):

```text
$ curl -i http://127.0.0.1:5210/orders/7
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json
Transfer-Encoding: chunked

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": { "X-Tenant": ["'X-Tenant' is required."] },
  "errorCodes": { "X-Tenant": ["Required"] }
}
```

A value that does not parse (Development):

```text
$ curl -i -H 'X-Tenant: acme' 'http://127.0.0.1:5210/orders/7?page=two'
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json
Transfer-Encoding: chunked

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": { "page": ["The value 'two' is not valid for 'page'."] },
  "errorCodes": { "page": ["Invalid"] }
}
```

A member of an `[AsParameters]` group is named by its own request name: `/list?q=x&page=z` reports `Page`, and
`/list` alone reports `q` as required.

A JSON body that the serializer rejects reports the path of the offending member as the key: the body
`{"items":[{"sku":"a","qty":"x"}]}` of `/checkout` reports `items[0].qty`. A problem with the body as a whole has the
empty key. The bodies below come from `POST /products`, an endpoint that takes `record Product(string Name, int Price)`
(Development):

```text
$ curl -i --json '{"name":"pen","price":"x"}' http://127.0.0.1:5210/products
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json
Transfer-Encoding: chunked

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": { "price": ["The JSON value could not be converted to Shop.Endpoints.Product."] },
  "errorCodes": { "price": ["Json"] }
}
```

```text
$ curl -i --json '{"name":"pen",' http://127.0.0.1:5210/products
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json
Transfer-Encoding: chunked

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": { "": ["Expected start of a property name or value, but instead reached end of data."] },
  "errorCodes": { "": ["Json"] }
}
```

```text
$ curl -i --json '' http://127.0.0.1:5210/products
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json
Transfer-Encoding: chunked

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": { "": ["A request body is required."] },
  "errorCodes": { "": ["Required"] }
}
```

The errors of a validator come in the same shape and under the same naming rules. This endpoint takes a cart whose
validator checks every item:

```csharp
sealed record Item(string Sku, [property: JsonPropertyName("qty")] int Quantity);

sealed record Cart(List<Item> Items);

sealed class ItemValidator : Validator<Item>
{
    public ItemValidator()
    {
        RuleFor(x => x.Sku)
            .NotEmpty();
        RuleFor(x => x.Quantity)
            .GreaterThan(0);
    }
}

sealed class CartValidator : Validator<Cart>
{
    public CartValidator()
        => RuleForEach(x => x.Items)
            .SetValidator<ItemValidator>();
}

sealed class Checkout : IEndpoint
{
    public static void Map(IEndpointBuilder builder) => builder.MapPost("/checkout");

    public int Handle(Cart cart) => cart.Items.Count;
}
```

The `qty` key below is the JSON name that `[JsonPropertyName("qty")]` gives to `Item.Quantity`, not the property's CLR
name. The validators are ordinary classes registered by `AddFluentEndpoints()`. Their messages are the same in every
environment, and so are the cap and the limits below. In Development the checkout answers:

```text
$ curl -i --json '{"items":[{"sku":"a","qty":0},{"sku":"","qty":2}]}' http://127.0.0.1:5210/checkout
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json
Transfer-Encoding: chunked

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "items[0].qty": ["'Quantity' must be greater than 0."],
    "items[1].sku": ["'Sku' must not be empty."]
  },
  "errorCodes": {
    "items[0].qty": ["GreaterThan"],
    "items[1].sku": ["NotEmpty"]
  }
}
```

### Error codes

Next to `errors`, the body carries `errorCodes`: the same keys in the same order, with one code for each message. A
validator's message carries the code of its rule (`NotEmpty`, `GreaterThan`). A binding message carries `Required` for
a missing value, file or body and for a `BindAsync` that returns `null`, `Invalid` for a value that `TryParse`
rejects, and `Json` for a body the serializer rejects. A message without a code, such as the entries that the limits
below add, has `null`. The codes stay when the binding messages are hidden, because the code values reveal no input.

Binding messages and the entries of the limits are English and are not translated:
[`IValidationMessageProvider`](validation.md#messages-and-translations) serves validator messages only. A client that
shows its own text maps `Required`, `Invalid` and `Json`, and the entries with a `null` code.

Clients can branch on a code instead of a message. `FluentEndpointsOptions.IncludeErrorCodes` is on by default; set it
to `false` to leave the member out of the body and out of the OpenAPI document:

```csharp
builder.Services.Configure<FluentEndpointsOptions>(options => options.IncludeErrorCodes = false);
```

In Development, the checkout above then answers:

```text
$ curl -i --json '{"items":[{"sku":"a","qty":0},{"sku":"","qty":2}]}' http://127.0.0.1:5210/checkout
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json
Transfer-Encoding: chunked

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "items[0].qty": ["'Quantity' must be greater than 0."],
    "items[1].sku": ["'Sku' must not be empty."]
  }
}
```

### Error details

The messages of a value error and of a JSON error can carry the input and .NET type names, as `Shop.Endpoints.Product`
above does. `FluentEndpointsOptions.IncludeBindingErrorDetails` decides whether the client sees them. Unless the
application sets it, details are shown in the Development environment and hidden elsewhere. When they are hidden, a
value error reads `The value is not valid for '{name}'.`, where `{name}` is the request name of the value even when
`DictionaryKeyPolicy` converts its key, and a JSON error reads `The request body is not valid.`.
Missing values, the missing body and the messages of validators are not affected. The detailed message stays in the
Debug log. A JSON error keeps its JSON path as the key, as MVC does, so a member name or dictionary key that the client
sent can appear there. A 400 holds at most one such key, since deserialization stops at the first error, and it appears
under `errors` and, while `IncludeErrorCodes` is on, under `errorCodes`.

The same requests in the Production environment:

```text
$ curl -i -H 'X-Tenant: acme' 'http://127.0.0.1:5210/orders/7?page=two'
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json
Transfer-Encoding: chunked

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": { "page": ["The value is not valid for 'page'."] },
  "errorCodes": { "page": ["Invalid"] }
}
```

```text
$ curl -i --json '{"name":"pen","price":"x"}' http://127.0.0.1:5210/products
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json
Transfer-Encoding: chunked

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": { "price": ["The request body is not valid."] },
  "errorCodes": { "price": ["Json"] }
}
```

```text
$ curl -i --json '{"name":"pen",' http://127.0.0.1:5210/products
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json
Transfer-Encoding: chunked

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": { "": ["The request body is not valid."] },
  "errorCodes": { "": ["Json"] }
}
```

An explicit setting wins in every environment, and in whichever order it is configured relative to
`AddFluentEndpoints()`:

```csharp
builder.Services.Configure<FluentEndpointsOptions>(options => options.IncludeBindingErrorDetails = true);
```

With it, the Production request for `?page=two` answers `The value 'two' is not valid for 'page'.` Set to `false`, the
same request in Development answers `The value is not valid for 'page'.`

### Protocol errors

An error of the protocol keeps its status code and answers with an empty body:

- a content type that is not `application/json` or `+json`: 415, and 415 on a file endpoint for a content type that is
  not a form;
- a `charset` that names no usable encoding (`bogus`, `utf-7`, or a `charset=` without a value): 415. A `charset`
  without `=` counts as absent;
- a file endpoint with an invalid antiforgery token: 400, and 400 for a form that is missing or cannot be read;
- a body larger than the server's limit: 413, or the status that a `BadHttpRequestException` carries.

```text
$ curl -i -H 'Content-Type: text/plain' -d 'pen' http://127.0.0.1:5210/products
HTTP/1.1 415 Unsupported Media Type
Content-Length: 0
```

```text
$ curl -i -H 'Content-Type: application/json; charset=bogus' \
    -d '{"name":"pen","price":3}' http://127.0.0.1:5210/products
HTTP/1.1 415 Unsupported Media Type
Content-Length: 0
```

A body in another encoding that does exist is transcoded: `charset=utf-16` with a UTF-16 body answers 200, and a quoted
charset reads like an unquoted one. A body of more than 20 bytes against a server whose `MaxRequestBodySize` is 20:

```text
$ curl -i --json '{"name":"a-rather-long-product-name","price":3}' http://127.0.0.1:5210/products
HTTP/1.1 413 Payload Too Large
Content-Length: 0
Connection: close
```

A file endpoint answers 415 for a body that is not a form and 400 for one that cannot be read:

```text
$ curl -i --json '{}' http://127.0.0.1:5210/files
HTTP/1.1 415 Unsupported Media Type
Content-Length: 0
```

```text
$ curl -i -H 'Content-Type: multipart/form-data; boundary=x' -d 'garbage' http://127.0.0.1:5210/files
HTTP/1.1 400 Bad Request
Content-Length: 0
```

Status code pages can fill these empty bodies, as for any ASP.NET Core application: with `UseStatusCodePages()`
the 415 above carries the text `Status Code: 415; Unsupported Media Type`.

### How the body is written

Without `AddProblemDetails()`, FluentEndpoints writes the 400 as `application/problem+json` itself, with the encoder and
indentation of the application's JSON options. That also works in a Native AOT application that never configured
problem details. With `IProblemDetailsService` registered, the body goes through the service and the application's
customization applies, as it does for `TypedResults.ValidationProblem`. The codes are then
`ProblemDetails.Extensions["errorCodes"]`, a `Dictionary<string, string?[]>` that `CustomizeProblemDetails` can read.
Both writers apply the application's `DictionaryKeyPolicy` to the keys of `errors` and `errorCodes`; the naming policy,
which the keys of a body already follow, is not applied a second time. Two keys that the policy converts to one name
are written as two JSON members with that same name, as System.Text.Json writes them, so a client that keeps the last
member loses the messages of the first. Here the application customized the details with
`CustomizeProblemDetails = context => context.ProblemDetails.Extensions["service"] = "shop"`
(Development):

```text
$ curl -i --json '{"items":[{"sku":"a","qty":0},{"sku":"","qty":2}]}' http://127.0.0.1:5210/checkout
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json
Transfer-Encoding: chunked

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "items[0].qty": ["'Quantity' must be greater than 0."],
    "items[1].sku": ["'Sku' must not be empty."]
  },
  "errorCodes": {
    "items[0].qty": ["GreaterThan"],
    "items[1].sku": ["NotEmpty"]
  },
  "service": "shop"
}
```

(With the service, `traceId` is part of the body as well.)

Bad requests do not throw, in Development too: `RouteHandlerOptions.ThrowOnBadRequest` is not read. Each rejected
value is logged at the Debug level, in the category `FluentEndpoints`, with its detailed message whatever the setting
of `IncludeBindingErrorDetails` says:

```text
dbug: FluentEndpoints[1]
      Rejected the request value 'price': The JSON value could not be converted to Shop.Endpoints.Product.
```

### Limits

A request cannot make the list of validation messages grow without bound. Three options of `FluentEndpointsOptions`
limit it: the first caps the whole list, binding errors included, and the other two bound the validation of each
parameter:

| Option                | Default | Meaning                                                                         |
|-----------------------|---------|---------------------------------------------------------------------------------|
| `MaxValidationErrors` | 200     | The most messages one 400 lists. `int.MaxValue` turns the cap off.              |
| `MaxValidationDepth`  | 64      | The most levels of nested objects that the validation of one parameter walks.   |
| `MaxValidatedObjects` | 100,000 | The most objects that the validation of one parameter visits.                   |

Each rejects a value below 1. Every collection item and every descent into a nested object counts for
`MaxValidatedObjects`, so raise it for a body with more items, such as a bulk import:

```csharp
builder.Services.Configure<FluentEndpointsOptions>(options =>
{
    options.MaxValidationErrors = 500;
    options.MaxValidationDepth = 32;
    options.MaxValidatedObjects = 1_000_000;
});
```

The key of a JSON error is bounded only by the request body limit. With the codes on, the response carries the key
twice, and a JSON path escapes `'` as `\'`, whose backslash the writer escapes again, so with the default encoder the
keys alone can reach six times the size of the body, and sixteen times with an encoder that escapes HTML characters,
such as `JavaScriptEncoder.Default`. A detailed message can name the member once more, as System.Text.Json's message
for an unmapped member does under `JsonUnmappedMemberHandling.Disallow`.

Validators stop collecting one error past the cap, so a body with thousands of invalid items does not run every rule. A
cut list ends with one more entry under the empty key. In Development, this is the checkout of four items with a cap
of 2:

```text
$ curl -i --json \
    '{"items":[{"sku":"a","qty":1},{"sku":"b","qty":0},{"sku":"","qty":0},{"sku":"","qty":-1}]}' \
    http://127.0.0.1:5210/checkout
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json
Transfer-Encoding: chunked

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "items[1].qty": ["'Quantity' must be greater than 0."],
    "items[2].sku": ["'Sku' must not be empty."],
    "": ["The maximum number of errors has been reached."]
  },
  "errorCodes": {
    "items[1].qty": ["GreaterThan"],
    "items[2].sku": ["NotEmpty"],
    "": [null]
  }
}
```

Past `MaxValidationDepth` or `MaxValidatedObjects`, the validation of that parameter ends with one entry,
`The value is nested too deeply or holds too many objects to validate.`, under the empty key of a body, or under the
request name of any other source. When the list already holds the error cap, the cap's entry takes its place. The
limits apply to every request, because with `ReferenceHandler.Preserve` a small body can name one object on many paths
or build a chain deeper than the serializer's depth limit. The same request in Development with `MaxValidatedObjects`
set to 3:

```text
$ curl -i --json \
    '{"items":[{"sku":"a","qty":1},{"sku":"b","qty":0},{"sku":"","qty":0},{"sku":"","qty":-1}]}' \
    http://127.0.0.1:5210/checkout
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json
Transfer-Encoding: chunked

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": { "": ["The value is nested too deeply or holds too many objects to validate."] },
  "errorCodes": { "": [null] }
}
```

## JSON strictness

By default, System.Text.Json accepts `null` for a non-nullable reference-type member, and fills in `default` for a
constructor parameter that the body leaves out. Two flags of the serializer options turn both checks on:

```csharp
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.RespectNullableAnnotations = true;
    options.SerializerOptions.RespectRequiredConstructorParameters = true;
});
```

FluentEndpoints does not set these flags for you. Both are part of the `JsonSerializerOptions.Strict` preset. Members
marked `required` or `[JsonRequired]` are checked without them.

With the flags on, a body that breaks the contract answers 400, with the code `Json`. The endpoint is

```csharp
record Product(string Name, int Price);

sealed class CreateProduct : IEndpoint
{
    public static void Map(IEndpointBuilder builder) => builder.MapPost("/products");

    public Product Handle(Product product) => product;
}
```

and a `null` name answers (Development):

```text
$ curl -i --json '{"name":null,"price":3}' http://127.0.0.1:5210/products
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json
Transfer-Encoding: chunked

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "name": [
      "The constructor parameter 'Name' on type 'Shop.Endpoints.Product' doesn't allow null values.
       Consider updating its nullability annotation."
    ]
  },
  "errorCodes": { "name": ["Json"] }
}
```

A missing member is reported against the body as a whole, so its key is empty (Development):

```text
$ curl -i --json '{"price":3}' http://127.0.0.1:5210/products
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json
Transfer-Encoding: chunked

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "": [
      "JSON deserialization for type 'Shop.Endpoints.Product' was missing required properties including: 'name'."
    ]
  },
  "errorCodes": { "": ["Json"] }
}
```

In Production the same two requests answer with the generic texts of [Error details](#error-details):

```text
$ curl -i --json '{"name":null,"price":3}' http://127.0.0.1:5210/products
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json
Transfer-Encoding: chunked

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": { "name": ["The request body is not valid."] },
  "errorCodes": { "name": ["Json"] }
}
```

```text
$ curl -i --json '{"price":3}' http://127.0.0.1:5210/products
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json
Transfer-Encoding: chunked

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": { "": ["The request body is not valid."] },
  "errorCodes": { "": ["Json"] }
}
```

The flags apply to responses too. A handler that returns `null` for a non-nullable reference-type member fails with a
500, and in the Development environment the message is
`The property or field 'customer' on type 'Shop.Endpoints.Order' doesn't allow getting null values. Consider
updating its nullability annotation.`

## Responses

The return value of `Handle` becomes the response:

- `void`, `Task` and `ValueTask`: 200 without a body;
- `IResult`, or a task of it: the result is executed;
- `string`: the text, as `text/plain; charset=utf-8`;
- any other type, `IAsyncEnumerable<T>` included: JSON, written from the type's `JsonTypeInfo`.

`async void` is a build error ([FE0014](diagnostics.md#fe0014)). `Results<...>` works as in minimal APIs:

```csharp
sealed class Maybe : IEndpoint
{
    public static void Map(IEndpointBuilder builder) => builder.MapGet("/maybe/{id:int}");

    public async Task<Results<Ok<Order>, NotFound>> Handle(int id)
    {
        await Task.Yield();
        return id == 1
            ? TypedResults.Ok(new Order(1, "Alice"))
            : TypedResults.NotFound();
    }
}
```

```text
$ curl -i http://127.0.0.1:5210/maybe/1
HTTP/1.1 200 OK
Content-Type: application/json; charset=utf-8
Transfer-Encoding: chunked

{"id":1,"customer":"Alice"}
```

```text
$ curl -i http://127.0.0.1:5210/maybe/2
HTTP/1.1 404 Not Found
Content-Length: 0
```

A result such as `TypedResults.Created` sets its own status and headers:

```text
$ curl -i --json '{"name":"pen","price":3}' http://127.0.0.1:5210/created
HTTP/1.1 201 Created
Content-Type: application/json; charset=utf-8
Location: /products/pen
Transfer-Encoding: chunked

{"name":"pen","price":3}
```

As in minimal APIs, a `null` `IResult` fails the request with an `InvalidOperationException`, and a JSON value whose
runtime type is not the declared type is written by its runtime type, unless the declared type configures polymorphism,
as `[JsonDerivedType]` does. With filters, the result of `Handle` and a result that a filter returns on its own are
written by their runtime type.

## Differences from minimal APIs

An endpoint answers a request as a minimal API handler with the same parameters would, except for the differences
below. The list is complete.

- **Build errors** (see [What is not supported](#what-is-not-supported) and [Diagnostics](diagnostics.md)), among
  them: `[FromServices]` and `[FromKeyedServices]` on a parameter ([FE0004](diagnostics.md#fe0004)) and a parameter
  of an interface, abstract class or delegate type ([FE0007](diagnostics.md#fe0007)); forms
  ([FE0005](diagnostics.md#fe0005)); a second body ([FE0006](diagnostics.md#fe0006)); an `async void` `Handle`
  ([FE0014](diagnostics.md#fe0014)), which a minimal API accepts as `void` and answers before it finishes; and, as
  [FE0008](diagnostics.md#fe0008), a `TryParse` or `BindAsync` method without its interface, a type with both
  interfaces and no explicit source, two shapes a minimal API binds (a required `[AsParameters]` member that cannot be
  set, and a binding attribute other than ASP.NET Core's own), and the shapes a minimal API rejects when it builds the
  endpoint or on every request (a `[FromRoute]` array or `StringValues`, duplicate names, and
  `[FromForm(Name = ...)]` on `IFormFileCollection`).
- **Services are never inferred.** A complex type without an attribute is always the body, where a minimal API takes
  a registered service from the container. A parameter of a concrete service class therefore compiles and is read as
  the body (see [What is not supported](#what-is-not-supported)).
- **Bad requests do not throw.** A value error answers 400 with a validation problem that names the value (see
  [Value errors](#value-errors)). A minimal API answers it with an empty 400 and writes a problem details body only for
  a JSON error and only with `AddProblemDetails()`. While `ThrowOnBadRequest` is on, as it is in Development, a minimal
  API throws instead, for value errors and for protocol errors such as a body without a content type, an invalid
  antiforgery token or a form it cannot read.
- **Filters see only valid requests.** They do not run when binding or validation fails (see
  [What a request meets, in order](filters-and-conventions.md#what-a-request-meets-in-order)). A minimal API runs them
  on a binding failure other than a body it cannot read, with the status already 400 and default arguments.
- **Objects are created late.** The endpoint is created after binding and validation (see [Errors](#errors)), and an
  `[AsParameters]` group after all its members bind (see [Groups of parameters](#groups-of-parameters)). A minimal API
  creates the endpoint for a rejected request too, and constructs the group even when a member failed to bind.
- **Requests that a minimal API fails on are answered or bound.** A `charset` that names no usable encoding answers 415
  and a quoted charset is read (see [Protocol errors](#protocol-errors)), a JSON `null` for a nullable enum body binds
  its declared default, and `nint value = 0` binds. A minimal API throws on each of them, for `nint` when it builds the
  endpoint. A type whose `TryParse` or `BindAsync` has any other shape is a JSON body like any complex type (see
  [FE0008](diagnostics.md#fe0008)), where a minimal API throws an `InvalidOperationException` when it builds the
  endpoint.
- **Microsoft's `AddValidation()`** does not check a type that only a `Handle` takes unless the type is marked
  `[ValidatableType]` (see [ASP.NET Core's validation alongside](validation.md#aspnet-cores-validation-alongside) and
  [FE0016](diagnostics.md#fe0016)).
- **A `Handle` declared to return `Task` that returns `null`** fails with an `InvalidOperationException` that says so,
  where a minimal API throws a `NullReferenceException`.
- **Every endpoint has a name** (see [Endpoint names](selectors-and-groups.md#endpoint-names)), and a route written
  without a leading slash gets one (see
  [Routes without a leading slash](selectors-and-groups.md#routes-without-a-leading-slash)).
- **An endpoint that binds from the request declares a 400 validation problem**, and its OpenAPI operation differs only
  as [OpenAPI](openapi.md) says.
