# Diagnostics

FluentEndpoints reports every problem it can find at build time. Rules `FE0001` to `FE0016` come from the analyzers in
the `FluentEndpoints` package. Rules `FE1001` to `FE1006` come from the analyzers in `FluentEndpoints.Validation`.

The IDE links each rule to its section here. Every rule except `FE0016` has the severity `Error`, so a build with a
violation fails; `FE0016` is a warning. For an endpoint that breaks FE0001 to FE0008, FE0012 or FE0014, the generator
emits a mapping method that throws `InvalidOperationException` naming the endpoint, so a build that lowers the
severity fails when the application starts and maps its endpoints, instead of leaving the endpoint unmapped. A type
that breaks FE0013 is not mapped at all: it gets no registration and no mapping method.

The package also ships a suppressor, `FESP0001`. It suppresses `CA1822` ("Mark members as static") on `Handle`, which
must stay an instance method. It has no section, because it reports nothing.

The examples below each report their rule and nothing else. They assume these usings:

- `FE0…` examples: a web project's implicit usings, plus `using FluentEndpoints;` and
  `using FluentEndpoints.Validation;`.
- `FE1…` examples: a plain project's implicit usings, plus `using FluentEndpoints.Validation;`. The validation library
  needs no ASP.NET Core.

Code fixes: `FE0001` adds a `Handle` method, `FE0002` makes `Handle` a public instance method, `FE0004` and `FE0007`
inject a service through the constructor, `FE0009` chooses a validator or disables validation, and `FE1002` removes
the explicit selector text.

## FE0001

**Endpoint does not declare a Handle method** (error).

Reported on a class or record that implements `IEndpoint` and declares no method named `Handle`. A `Handle` inherited
from a base class does not count; a static, private or generic `Handle` is FE0002 instead. Declare `Handle` on the
endpoint itself; the code fix adds it to a class or a record.

```csharp
sealed class Ping : IEndpoint
{
    public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");
}
```

## FE0002

**Handle has an unsupported signature** (error).

Reported when `Handle` is static, generic or not public. The endpoint is resolved from dependency injection and `Handle`
is called on the instance, so it must be a public, non-static, non-generic method.
The code fix makes `Handle` public and non-static, so a caller that invokes it as `Ping.Handle()` stops compiling. It
is not offered for a generic, `partial` or `override` `Handle`.

```csharp
sealed class Ping : IEndpoint
{
    public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");

    public static string Handle() => "pong";
}
```

## FE0003

**Endpoint declares more than one Handle method** (error).

Reported on every `Handle` overload of an endpoint. The generator maps one handler per endpoint, so keep one `Handle`
and move the other into its own endpoint.

```csharp
sealed class Ping : IEndpoint
{
    public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");

    public string Handle() => "pong";

    public string Handle(int id) => "pong";
}
```

## FE0004

**Handle takes a service** (error).

Reported on a `Handle` parameter, or an `[AsParameters]` member, marked `[FromServices]` or `[FromKeyedServices]`.
Services reach an endpoint through its constructor, never through `Handle`. Move the parameter to the constructor.

The code fix "Inject '<name>' through the constructor" does the move: it appends the parameter to the primary
constructor of the class, creating one if the class has none, and keeps the type, the name, a default value and
`[FromKeyedServices]`. It is offered only for a direct `Handle` parameter of a class. It is not offered for a record, a
class that declares an explicit instance constructor, a partial class whose primary constructor is in another part, a
partial `Handle`, an `[AsParameters]` group, or a name that the class, a base class, an enclosing type or the primary
constructor already uses.

```csharp
using Microsoft.AspNetCore.Mvc;

interface IClock;

sealed class Ping : IEndpoint
{
    public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");

    public string Handle([FromServices] IClock clock) => "pong";
}
```

## FE0005

**Form binding is not supported** (error).

Reported on a parameter that binds a form: `[FromForm]` on anything other than `IFormFile` and `IFormFileCollection`, or
an `IFormCollection` parameter. Send other data as a JSON body.

```csharp
using Microsoft.AspNetCore.Mvc;

sealed class Rename : IEndpoint
{
    public static void Map(IEndpointBuilder builder) => builder.MapPost("/rename");

    public string Handle([FromForm] string name) => name;
}
```

## FE0006

**Handle has more than one body** (error).

Reported on each body after the first: a second JSON body, explicit or inferred, or a JSON body together with files. An
endpoint has one body. Two inferred bodies usually mean that one of them is a service, which belongs in the constructor.
Arrays of parsable types, such as `int[]` and `string[]`, are not counted: they are query values on GET-like routes. Two
of them, or one and a complex type, on a POST, PUT or PATCH route compile and fail when the endpoints are built; see
[Requests and responses](requests-and-responses.md#what-is-not-supported).

```csharp
sealed record Order(string Name);

sealed class Compare : IEndpoint
{
    public static void Map(IEndpointBuilder builder) => builder.MapPost("/compare");

    public bool Handle(Order first, Order second) => first == second;
}
```

## FE0007

**Parameter cannot be read from the body** (error).

Reported on a parameter without a source attribute whose type is an interface, an abstract class or a delegate, which
the binder would read from the JSON body. It is almost always a service: inject it through the constructor. To read such
a type from the body on purpose, mark it `[FromBody]`.

Types that a body can be are not reported: those that implement `IEnumerable`, the types of `System.Text.Json` such as
`JsonNode`, and interfaces and abstract classes marked with an attribute of that namespace, such as `[JsonPolymorphic]`.
A service of such a type, for example `IEnumerable<IHandler>`, compiles; see
[Requests and responses](requests-and-responses.md#what-is-not-supported) for what it does.

The code fix "Inject '<name>' through the constructor" moves the parameter to the primary constructor of the class,
under the same conditions as for FE0004.

```csharp
interface IClock;

sealed class Ping : IEndpoint
{
    public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");

    public string Handle(IClock clock) => "pong";
}
```

## FE0008

**Unsupported Handle parameter** (error).

Reported on a parameter that the generator cannot bind. The message names the reason: a `ref`, `in` or `out` parameter,
a pointer, a function pointer, a ref struct, a nested `[AsParameters]`, an `[AsParameters]` type that is nullable,
abstract, not a class or a struct, or has no usable public constructor, a `[FromRoute]` array, duplicate names, a
required member that cannot be set, `[FromForm(Name = ...)]` on `IFormFileCollection`, a `BindAsync` or `TryParse`
method without its interface, a type with both interfaces and no explicit source, an explicit `[FromRoute]`,
`[FromQuery]` or `[FromHeader]` on a type that has no parser, or a binding attribute other than ASP.NET Core's own.
Custom types bind only through `IParsable<T>` and `IBindableFromHttpContext<T>`.

A `TryParse` or `BindAsync` method counts in these shapes: a public static `bool TryParse(string, out T)` or
`bool TryParse(string, IFormatProvider, out T)`, or a public static `ValueTask<T?> BindAsync(HttpContext)` or
`ValueTask<T?> BindAsync(HttpContext, ParameterInfo)`, where `T` is the type or a base class of it. An array of a type
with such a `TryParse` is reported too. A method of any other shape is ignored, so a parameter of the type without an
attribute reads the JSON body. A `[FromBody]` parameter and a collection other than an array read the body whatever
methods the type has, and `[FromQuery]` on a type that implements `IParsable<T>` and also has a `BindAsync` parses the
query value.

```csharp
sealed class Count : IEndpoint
{
    public static void Map(IEndpointBuilder builder) => builder.MapGet("/count");

    public string Handle(ref int count) => "";
}
```

## FE0009

**Endpoint must choose a validator** (error).

Reported when a type that the endpoint takes has more than one registrable validator in the project, and `Map` neither
picks one with `.AddValidation<TValidator>()` nor calls `.DisableValidation()`. Pick the validator, or turn validation
off for the endpoint.

The code fix offers one action per candidate validator, "Validate with 'TValidator'", and "Disable validation". Each
appends its call to every route that `Map` maps on its own builder parameter: the expression body, an expression
statement or a local variable's initializer, in the `Map` declared on the endpoint itself. A route inside a lambda or a
local function is left alone, and a chain whose calls start their own lines gets the call on its own line. A validator
choice belongs to the one endpoint it is written in. The fix adds `using FluentEndpoints;` or
`using Microsoft.AspNetCore.Builder;` when the file does not import it. It is not offered when `Map` maps no route
itself, for example when it passes the builder to a helper, even a helper that returns the route, or when `Map` is
inherited from a base type.

```csharp
sealed record Order(string Name);

sealed class OrderValidator : Validator<Order>;

sealed class StrictOrderValidator : Validator<Order>;

sealed class Place : IEndpoint
{
    public static void Map(IEndpointBuilder builder) => builder.MapPost("/orders");

    public string Handle(Order order) => order.Name;
}
```

## FE0010

**Validator does not fit the endpoint** (error).

Reported on `.AddValidation<TValidator>()` in `Map` when `TValidator` is not a validator, or is a validator for a type
that no `Handle` parameter has. Name a validator of one of the types `Handle` takes.

```csharp
sealed record Order(string Name);

sealed class Clock;

sealed class Place : IEndpoint
{
    public static void Map(IEndpointBuilder builder) => builder.MapPost("/orders").AddValidation<Clock>();

    public string Handle(Order order) => order.Name;
}
```

## FE0011

**Validator cannot be registered** (error).

Reported on an endpoint when a validator for a type it takes cannot be registered automatically, because it is private,
protected, file-local or nested in such a type, or because dependency injection cannot construct it while the type has
no registrable validator. It is not reported when `Map` picks a validator for that type with
`.AddValidation<TValidator>()` or calls `.DisableValidation()`. It is also reported on `.AddValidation<TValidator>()`
for such a validator of the project. For a validator that dependency injection cannot construct, add a registrable
validator for the type (accessible, with a constructor that dependency injection can satisfy). That does not help an
inaccessible validator: pick a validator for the endpoint with `.AddValidation<TValidator>()`, turn validation off with
`.DisableValidation()`, or move the validator out of private, protected and file-local scope.

```csharp
sealed record Order(string Name);

sealed class OrderValidator : Validator<Order>
{
    public OrderValidator(int maxLength)
    {
    }
}

sealed class Place : IEndpoint
{
    public static void Map(IEndpointBuilder builder) => builder.MapPost("/orders");

    public string Handle(Order order) => order.Name;
}
```

## FE0012

**Unsupported Handle return type** (error).

Reported when `Handle` returns a ref-like type, a pointer, a function pointer, or an awaitable other than `Task` and
`ValueTask`. Return a type that can be written as a response.

```csharp
sealed class Numbers : IEndpoint
{
    public static void Map(IEndpointBuilder builder) => builder.MapGet("/numbers");

    public Span<int> Handle() => default;
}
```

## FE0013

**Endpoint type is not supported** (error).

Reported on a type that implements `IEndpoint` but cannot be generated: a struct, a generic type or one nested in a
generic type, or a type that is private, protected, file-local or nested in such a type. The generated code registers
the endpoint and calls its `Map` and `Handle` from other files of the assembly, so an endpoint is a non-generic class or
record class that the whole assembly can reach. The rule replaces FE0001 to FE0003 for that type.

```csharp
sealed class Ping<T> : IEndpoint
{
    public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");

    public string Handle() => "pong";
}
```

## FE0014

**Handle is async void** (error).

Reported on an `async void` `Handle`. The response would start before the method finishes, and an exception it throws
would end the process. Return `Task` or `ValueTask`.

```csharp
sealed class Ping : IEndpoint
{
    public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");

    public async void Handle() => await Task.Yield();
}
```

## FE0015

**Validator of an [AsParameters] member does not run** (error).

Reported on an `[AsParameters]` parameter once per member whose type has a registrable validator in the project, when
the group's own type has no validator in the project and `Map` neither picks a validator for the group nor calls
`.DisableValidation()`. Members of a group are validated only through a validator for the group. Add one that composes
the member's validator with `SetValidator`.

```csharp
using Microsoft.AspNetCore.Mvc;

sealed record Payment(decimal Amount);

sealed record PaymentRequest(int Id, [FromBody] Payment Payment);

sealed class PaymentValidator : Validator<Payment>;

sealed class Pay : IEndpoint
{
    public static void Map(IEndpointBuilder builder) => builder.MapPut("/payments");

    public string Handle([AsParameters] PaymentRequest request) => "";
}
```

## FE0016

**Microsoft's validation runs next to FluentEndpoints endpoints** (warning).

Reported on a call to Microsoft's `AddValidation()` (`Microsoft.Extensions.Validation`) in a project that declares at
least one endpoint. Microsoft's generator finds the types to validate only in the lambdas of `Map*` calls or on types
marked `[ValidatableType]`, so the DataAnnotations of an unmarked type that only a `Handle` takes do not run.
Attributes on the `Handle` parameters themselves still run, so an endpoint can be validated by half. With
`AddValidation()`, Microsoft's filter wraps every endpoint whose `Handle` takes a complex type or an attributed
parameter, whether or not the type was found; only validating the type's members needs it found.

Validate with `FluentEndpoints.Validation` and remove the call. When the call serves minimal-API endpoints in the same
project, suppress `FE0016` at the call.

```csharp
sealed class Ping : IEndpoint
{
    public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");

    public string Handle() => "";
}

static class Startup
{
    public static void Configure(IServiceCollection services) => services.AddValidation();
}
```

## FE1001

**Rule selector must return its parameter or one of its members** (error).

Reported on a selector that is not a lambda whose body is its parameter or one property or field access on it. That
covers the selector of `RuleFor` and `RuleForEach` and the other member of a comparison, such as
`GreaterThan(x => x.Start)` or `InclusiveBetween(x => x.Min, x => x.Max)`. Error paths and the names in messages come
from the selector's source text, so `x => x.Name.Trim()` has no path. Validate nested objects with `SetValidator` or
`ChildRules`.

```csharp
sealed record Person(string Name);

sealed class PersonValidator : Validator<Person>
{
    public PersonValidator() => RuleFor(x => x.Name.Trim()).NotEmpty();
}
```

A comparison reads the other member from the same object, one level deep:

```csharp
sealed record Stay(DateOnly Start, DateOnly End);

sealed record Booking(DateOnly CheckOut, Stay Stay);

sealed class BookingValidator : Validator<Booking>
{
    public BookingValidator() => RuleFor(x => x.CheckOut).GreaterThan(x => x.Stay.Start);
}
```

## FE1002

**Selector expression is supplied by the compiler** (error).

Reported when an argument that `CallerArgumentExpression` fills from a selector is passed explicitly: the `expression`
argument of `RuleFor` and `RuleForEach`, and the `otherExpression`, `fromExpression` and `toExpression` arguments of
the comparisons with another member. Remove the argument.

The code fix "Let the compiler supply the selector text" removes the argument, positional or named, together with its
separating comma. It is offered when the selector that the argument belongs to is written as a lambda, because the
compiler then fills the omitted argument in with the lambda's text. It is not offered when that selector is a variable
or a parameter, as in a helper that forwards both arguments: the omitted argument would then hold the name of that
variable and not the text the caller wrote. Positional arguments after the removed one get their parameter names, so
each keeps its parameter: `InclusiveBetween(x => x.Min, x => x.Max, "Min", "Max")` becomes
`InclusiveBetween(x => x.Min, x => x.Max, toExpression: "Max")` when the fix is applied to `"Min"`.

```csharp
sealed record Person(string Name);

sealed class PersonValidator : Validator<Person>
{
    public PersonValidator() => RuleFor(x => x.Name, "Name").NotEmpty();
}
```

## FE1003

**A condition applies only to the rules added after it** (error).

Reported on a `When`, `WhenAsync` or `WhenValid` that no rule follows, so its condition applies to nothing.
`When(condition)`, `WhenAsync(condition)` and `WhenValid()` return the rules the condition applies to: add rules after
it, or, for `When` and `WhenValid`, pass them as a block.

```csharp
sealed record Person(string Name);

sealed class PersonValidator : Validator<Person>
{
    public PersonValidator()
    {
        When(x => x.Name.Length > 0);
    }
}
```

## FE1004

**Rules in a block go through the block's parameter** (error).

Reported on `RuleFor`, `RuleForEach`, `When`, `WhenAsync`, `WhenValid` or `Include` called on the
validator inside a `When`, `Otherwise` or `WhenValid` block or `ChildRules`.
There it adds an unconditional rule to the validator itself, not to the block. Call the method on the block's parameter.

```csharp
sealed record Person(string Name);

sealed class PersonValidator : Validator<Person>
{
    public PersonValidator()
    {
        When(x => x.Name.Length > 0, rules => { RuleFor(x => x.Name).NotEmpty(); });
    }
}
```

## FE1005

**Validator takes the scoped IValidator&lt;T&gt;** (error).

Reported on a constructor parameter of a validator that takes `IValidator<T>`. `AddValidator` registers the validator
class as a singleton and `IValidator<T>` as scoped, so the validator would capture a scoped service. Only public
constructors are checked. Take `Validator<T>` or the validator class instead, and use it through
`SetValidator(instance)` or `Include(instance)`.

```csharp
sealed record Address(string City);

sealed record Person(string Name, Address Address);

sealed class PersonValidator : Validator<Person>
{
    public PersonValidator(IValidator<Address> address) => RuleFor(x => x.Address).SetValidator(address);
}
```

## FE1006

**Message placeholder must be a name or a member access** (error).

Reported on a placeholder of an interpolated string that converts to `RuleMessage`, as in
`WithDefaultMessage(ctx => $"...")`, unless it is identifiers, `this` or a predefined type joined by `.`, with no
comment inside. The key of a placeholder is its source text without whitespace and `@`, and a translation refers to
the value by that key, as `{limit}` or `{options.Max}`. Any other expression has a key that no translation can
rely on. Assign the value to a local and use the local. A placeholder of type `RuleMessagePlaceholder`, such as
`ctx.PropertyName`, is not checked.

```csharp
sealed record Person(int Age);

sealed class PersonValidator : Validator<Person>
{
    public PersonValidator(int limit)
        => RuleFor(x => x.Age)
            .Must(age => age > limit * 2)
            .WithDefaultMessage(ctx => $"'{ctx.PropertyName}' must be above {limit * 2}.");
}
```
