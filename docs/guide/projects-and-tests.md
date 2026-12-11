# Projects and tests

FluentEndpoints works one project at a time: the source generator runs in the projects you choose, and each of them
registers and maps its own endpoints. This page covers which projects those are, how to split an application into
modules, and how to test the result.

Blocks that show a whole file include its `using` directives. The other blocks assume a web project's implicit usings
plus `using FluentEndpoints;`.

## Which projects run the generator

The generator ships inside the `FluentEndpoints` package, next to its other analyzers: the `FE` diagnostics, their code
fixes and the suppressor. A target in the package removes all of them from any project that does not reference the
package directly, so a project that gets `FluentEndpoints` only through a project reference compiles without them. The
`EnableFluentEndpointsGenerator` property overrides that rule:

| `EnableFluentEndpointsGenerator` | The generator and the analyzers run                                         |
|----------------------------------|-----------------------------------------------------------------------------|
| empty (the default)              | in a project with a direct `PackageReference` to `FluentEndpoints`          |
| `true`                           | in every project that gets the package, directly or through a reference     |
| `false`                          | in no project, even one with a direct `PackageReference`                    |

Set it in the project file:

```xml
<PropertyGroup>
  <EnableFluentEndpointsGenerator>false</EnableFluentEndpointsGenerator>
</PropertyGroup>
```

A web application references the package directly, so it generates by default. A class library that your application
references does not, unless it references the package itself or sets the property to `true`.

## What a generating project gets

Every project in which the generator runs gets two extension methods, whether or not it declares an endpoint yet:

- `AddFluentEndpoints(this IServiceCollection services)` registers the project's endpoints and validators, and returns
  nothing ([why](getting-started.md#the-first-endpoint));
- `MapFluentEndpoints(this IEndpointRouteBuilder builder)` maps the project's endpoints. An overload takes a selector
  such as `x => x.Users` that maps one namespace of them, and an `Except` extension leaves nested namespaces out.

Both are `internal`, and each covers only the endpoints of the project that generated it. An application with three
generating projects has three pairs, and each project has to register and map its own endpoints.

`MapFluentEndpoints` of a project needs that project's `AddFluentEndpoints` first. Mapping without it fails when the
application starts, with an `InvalidOperationException` that names the project:

> Unable to find the services for the endpoints of 'Feature'. Call AddFluentEndpoints() from 'Feature' while
> configuring services, before mapping its endpoints.

## Modules

An internal method cannot be called from another project, so a module that holds endpoints exposes two public wrappers
that call its own generated methods. The module is a class library that references the package directly:

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>

  <ItemGroup>
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
  </ItemGroup>

  <ItemGroup>
    <PackageReference Include="FluentEndpoints" Version="0.1.0" />
  </ItemGroup>

</Project>
```

It declares endpoints like any other project:

```csharp
using FluentEndpoints;

namespace Feature.Endpoints;

sealed class Status : IEndpoint
{
    public static void Map(IEndpointBuilder builder) => builder.MapGet("/feature/status");

    public string Handle() => "feature";
}
```

and offers the wrappers:

```csharp
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Feature;

public static class FeatureEndpoints
{
    public static IServiceCollection AddFeature(this IServiceCollection services)
    {
        services.AddFluentEndpoints();

        return services;
    }

    public static IEndpointConventionBuilder MapFeature(this IEndpointRouteBuilder routes)
        => routes.MapFluentEndpoints();
}
```

The application references the module, and registers and maps its own endpoints next to the module's:

```csharp
using Feature;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddFluentEndpoints();
builder.Services.AddFeature();

var app = builder.Build();
app.MapFluentEndpoints();
app.MapFeature();
app.Run();
```

`AddFeature` returns the service collection, as registration methods do by convention: it is code that every source
generator sees, so calls can be chained to it. `MapFeature` returns the convention builder of the group that holds the
module's endpoints.

Running the application answers the module's endpoint:

```text
$ curl -i http://127.0.0.1:5101/feature/status
HTTP/1.1 200 OK
Content-Type: text/plain; charset=utf-8
Transfer-Encoding: chunked

feature
```

Build a module against the FluentEndpoints version that the application runs: before 1.0.0, a minor version may change
the contract between generated code and the runtime.

## Validators from other assemblies

`AddFluentEndpoints` registers the validators declared in its own project, and the generator sees only those. A
validator that lives in another assembly, such as a shared library that holds a request type and its validator, is
registered by hand with `AddValidator<T, TValidator>()`:

```csharp
using Feature;
using Shared;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddFluentEndpoints();
builder.Services.AddFeature();
builder.Services.AddValidator<Note, NoteValidator>();

var app = builder.Build();
app.MapFluentEndpoints();
app.MapFeature();
app.Run();
```

When the project declares a validator for the same type too, the registration made last wins, as for any
[`AddValidator`](validation.md#registering-validators) call.

Do not leave the registration out. The generator cannot tell that `NoteValidator` exists, so an endpoint that takes a
`Note` builds without a diagnostic and runs without validation. Without the registration, a `Note` with an empty `Text`
is accepted:

```text
$ curl -i --json '{"text":""}' http://127.0.0.1:5101/notes
HTTP/1.1 200 OK
Content-Type: text/plain; charset=utf-8
Transfer-Encoding: chunked

Saved: 
```

With the registration it is rejected (the body is indented here, `curl` prints it on one line):

```text
$ curl -i --json '{"text":""}' http://127.0.0.1:5101/notes
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json
Transfer-Encoding: chunked

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": { "text": ["'Text' must not be empty."] },
  "errorCodes": { "text": ["NotEmpty"] }
}
```

## Calling `AddFluentEndpoints` more than once

`AddFluentEndpoints` of a project registers that project once. A second call adds nothing, and an endpoint type that
the application registered itself keeps its registration, because the generated method only adds the types that are
missing. Calling it again, from a module's wrapper and from a test as well, is harmless.

```csharp
using App.Endpoints;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace App.Tests;

public class RegistrationTests
{
    [Fact]
    public void Calling_AddFluentEndpoints_Again_Adds_Nothing()
    {
        var services = new ServiceCollection();
        services.AddFluentEndpoints();
        var registered = services.Count;

        services.AddFluentEndpoints();

        services.Count.ShouldBe(registered);
    }

    [Fact]
    public void An_Endpoint_Registered_First_Keeps_Its_Lifetime()
    {
        var services = new ServiceCollection().AddScoped<Greet>();

        services.AddFluentEndpoints();

        services.Single(x => x.ServiceType == typeof(Greet)).Lifetime.ShouldBe(ServiceLifetime.Scoped);
    }
}
```

## Projects joined by InternalsVisibleTo

Two generating projects that are joined by `InternalsVisibleTo` still compile. The project that is granted access sees
the other project's internals, and from then on it cannot call its own `AddFluentEndpoints()` or
`MapFluentEndpoints()`: the other project's generated method has the same name and signature, so the call is
ambiguous.

```xml
<ItemGroup>
  <InternalsVisibleTo Include="App" />
</ItemGroup>
```

In a module `Feature` with that item, the `AddFluentEndpoints()` call in `App` fails:

```text
error CS0121: The call is ambiguous between the following methods or properties
```

Do not grant `InternalsVisibleTo` between module projects. A module is reached through its public wrappers, so nothing
needs the internals. Where the grant is needed, as it is for a test project, set `EnableFluentEndpointsGenerator` to
`false` in the project that receives it.

## Test projects

### Testing over HTTP

Test the application with `WebApplicationFactory<Program>` from `Microsoft.AspNetCore.Mvc.Testing`. The `Program` class
that a web application's top-level statements produce is public, so the factory needs no access to the application's
internals. A test needs `InternalsVisibleTo` only to reach internal types, such as the endpoints in the unit test below
or the application's own `AddFluentEndpoints()`:

```xml
<ItemGroup>
  <InternalsVisibleTo Include="App.Tests" />
</ItemGroup>
```

The examples on this page test this endpoint, `POST /greetings`:

```csharp
using FluentEndpoints;
using FluentEndpoints.Validation;

namespace App.Endpoints;

sealed record Greeting(string Name);

sealed class GreetingValidator : Validator<Greeting>
{
    public GreetingValidator()
        => RuleFor(x => x.Name)
            .NotEmpty();
}

sealed class Greet : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapPost("/greetings")
            .AddValidation<GreetingValidator>();

    public string Handle(Greeting greeting) => $"Hello, {greeting.Name}";
}
```

A test project that only references the application needs nothing else. It has no direct reference to
`FluentEndpoints`, so the generator does not run in it, even if it declares endpoint classes of its own. The test
project of this example references `Microsoft.AspNetCore.Mvc.Testing`, `Shouldly` and `xunit.v3.mtp-v2`, and the
application:

```csharp
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Shouldly;
using Xunit;

namespace App.Tests;

public class GreetTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task Greets_A_Named_Visitor()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/greetings",
            new { name = "ada" },
            TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldBe("Hello, ada");
    }

    [Fact]
    public async Task Rejects_An_Empty_Name()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/greetings",
            new { name = "" },
            TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
```

The factory starts the application as `Program.cs` builds it, with its `AddFluentEndpoints()` and
`MapFluentEndpoints()`. Services are replaced through `WithWebHostBuilder` and `ConfigureTestServices` as in any
ASP.NET Core application.

A mistake that shows only when ASP.NET Core builds the endpoints, such as a validator choice that validates no
parameter of its endpoint (see [Validation conventions](filters-and-conventions.md#validation-conventions)), fails
the first request that a test sends, whatever its route, or a test that reads the `EndpointDataSource` after the
application has started.

### A test project that references the package

A test project that references `FluentEndpoints` itself runs the generator, and one that also has `InternalsVisibleTo`
from the application sees the application's `AddFluentEndpoints()` next to its own. The call is ambiguous, with the
CS0121 error shown above. Turn the generator off in that project:

```xml
<PropertyGroup>
  <EnableFluentEndpointsGenerator>false</EnableFluentEndpointsGenerator>
</PropertyGroup>

<ItemGroup>
  <PackageReference Include="FluentEndpoints" Version="0.1.0" />
</ItemGroup>
```

With the generator off, the project generates nothing, so an endpoint class declared in it is never registered or
mapped, and the analyzers are off too, so nothing reports it. Endpoints that only the tests need go into a project
shaped like a [module](#modules): a direct reference to the package, public wrappers, and no `InternalsVisibleTo`
between it and the application. A `WebApplicationFactory<Program>` serves what `Program.cs` maps, so a test of those
endpoints builds its own `WebApplication` on the test server of `Microsoft.AspNetCore.TestHost`, which
`Microsoft.AspNetCore.Mvc.Testing` brings, and calls the module's wrappers. Here the module `App.TestEndpoints` has an
`Echo` endpoint on `GET /test/echo/{text}` that returns the route value, and the wrappers `AddTestEndpoints` and
`MapTestEndpoints`:

```csharp
using System.Net;
using App.TestEndpoints;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Shouldly;
using Xunit;

namespace App.Tests;

public class EchoTests
{
    [Fact]
    public async Task Echoes_The_Route_Value()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddTestEndpoints();
        await using var app = builder.Build();
        app.MapTestEndpoints();
        await app.StartAsync(TestContext.Current.CancellationToken);

        var response = await app.GetTestClient().GetAsync("/test/echo/ada", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldBe("ada");
    }
}
```

### Unit-testing an endpoint

An endpoint is a class, so a unit test constructs it and calls `Handle`:

```csharp
using App.Endpoints;
using Shouldly;
using Xunit;

namespace App.Tests;

public class GreetHandleTests
{
    [Fact]
    public void Handle_Builds_The_Greeting()
    {
        var greeting = new Greet().Handle(new Greeting("ada"));

        greeting.ShouldBe("Hello, ada");
    }
}
```

Services reach an endpoint through its constructor, so a test passes fakes there. `Handle` runs without binding or
validation, because both happen in the generated request delegate before the endpoint is constructed. Test validators
on their own, and test what a client sees through the factory.
