# Selectors and groups

`MapFluentEndpoints` maps the endpoints of a project, all of them or a part chosen by namespace. This page covers
choosing that part, putting it under a prefix, applying conventions to it, and the names that endpoints get.

The blocks on this page that hold statements assume a web project's implicit usings, `using FluentEndpoints;` and a
`WebApplication` named `app`. Every endpoint class belongs to a project whose root namespace is `Shop`, laid out like
this:

```text
Endpoints/
  GetUser.cs                    namespace Shop.Endpoints
  Ping.cs                       namespace Shop.Endpoints
  Users/Get.cs                  namespace Shop.Endpoints.Users
  Users/List.cs                 namespace Shop.Endpoints.Users
  Users/Admin/Ban.cs            namespace Shop.Endpoints.Users.Admin
  Users/Internal/Reindex.cs     namespace Shop.Endpoints.Users.Internal
  Orders/Get.cs                 namespace Shop.Endpoints.Orders
```

Each class is an endpoint like this one:

```csharp
using FluentEndpoints;

namespace Shop.Endpoints.Users;

sealed class Get : IEndpoint
{
    public static void Map(IEndpointBuilder builder) => builder.MapGet("/users/{id}");

    public string Handle(int id) => $"user {id}";
}
```

## Mapping everything

`MapFluentEndpoints()` maps every endpoint of the project, whatever its namespace:

```csharp
app.MapFluentEndpoints();
```

## Mapping one namespace

The overload with a selector maps the endpoints of one namespace and of the namespaces below it. The selector is a
lambda over a tree that the generator builds from the namespaces of your endpoints; each namespace below
`{RootNamespace}.Endpoints` is a property of its parent:

```csharp
app.MapFluentEndpoints(x => x.Users);
```

This maps `Users.Get`, `Users.List`, `Users.Admin.Ban` and `Users.Internal.Reindex`, and nothing of `Orders`. A
selector can go deeper, as in `x => x.Users.Admin`.

An endpoint in `Shop.Endpoints` itself belongs to the root of the tree, so no namespace selector maps it; only
`MapFluentEndpoints()` and a selector of the root itself, such as `x => x` or `x => x.Except(...)`, do.

`{RootNamespace}` is the project's `RootNamespace` property, or its assembly name when that is not set. A segment of it
that is not an identifier is read as the IDE writes it in a namespace: `My-Api` as `My_Api`, `1Api` as `_1Api`. An
endpoint whose namespace is not below `{RootNamespace}.Endpoints` is placed relative to the first of these that its
namespace starts with:

1. `{RootNamespace}`, so `Shop.Billing` is `x.Billing`;
2. `Endpoints`;
3. nothing, which makes the whole namespace the path in the tree.

### Leaving namespaces out

`Except` leaves nested namespaces out of a selection:

```csharp
app.MapFluentEndpoints(x => x.Users.Except(u => u.Admin, u => u.Internal));
```

This maps `Users.Get` and `Users.List` only. `Except` takes any number of selectors, each relative to the node it is
called on.

## Conventions on a selection

`MapFluentEndpoints` returns an `IEndpointConventionBuilder` for the whole selection, so a convention applies to every
endpoint it maps:

```csharp
app.MapFluentEndpoints(x => x.Users)
    .WithTags("users")
    .RequireAuthorization();
```

Conventions on one endpoint belong in its `Map` method, as described in
[Filters and conventions](filters-and-conventions.md).

## Prefixes

A route group adds a prefix to everything that `MapFluentEndpoints` maps into it:

```csharp
app.MapGroup("/api").MapFluentEndpoints(x => x.Users);
```

The users are then at `/api/users` and `/api/users/{id}`. A group can also carry conventions, such as
`RequireAuthorization()`, for everything inside it.

## Endpoint names

Every endpoint has a name, the one that `WithName` sets. It is the name of its class, unless another endpoint of the
same project has that name too. This project has two classes called `Get`, so their names are the namespace path below
`Shop.Endpoints` plus the class name, while the other endpoints keep the name of their class:

```text
GetUser
Ping
Users.Get
List
Ban
Reindex
Orders.Get
```

When the path is shared too, the name is the full name of the class.

Names are also kept unique across the whole application when the endpoints are mapped:

- an endpoint whose name is already taken by an endpoint of another class gets the full name of its class. A module
  that has its own `Feature.Endpoints.GetUser` next to the application's `Shop.Endpoints.GetUser` is mapped like this:

  ```csharp
  app.MapFluentEndpoints();
  app.MapFeature();
  ```

  The application's endpoint keeps `GetUser`, and the module's is named `Feature.Endpoints.GetUser`;
- an endpoint whose name is taken by the same class, because the same selection is mapped twice or one `Map` declares
  several routes, gets the first free number from 2:

  ```csharp
  app.MapFluentEndpoints(x => x.Users);
  app.MapGroup("/api").MapFluentEndpoints(x => x.Users);
  ```

  The second selection is named `Users.Get2`, `List2`, `Ban2` and `Reindex2`.

A name does not depend on the selection that maps the endpoint: `x => x.Users` and `x => x` both name the endpoint
`Users.Get`.

An endpoint that calls `WithName` in its `Map` keeps that name. FluentEndpoints does not change it, and keeping it
unique is up to you.

## Routes without a leading slash

`MapFluentEndpoints` maps into an empty route group. That group adds the leading slash to a pattern written without one,
so the endpoint

```csharp
using FluentEndpoints;

namespace Shop.Endpoints;

sealed class Ping : IEndpoint
{
    public static void Map(IEndpointBuilder builder) => builder.MapGet("ping");

    public string Handle() => "pong";
}
```

has the route pattern `/ping`, which also shows in its display name, `HTTP: GET /ping => Handle`. Matching and link
generation do not change, and neither do the OpenAPI paths, because ApiExplorer trims the leading slash. For where
these paths sit next to plain `Map*` endpoints in the document, see [OpenAPI](openapi.md).

## A project that was not registered

`MapFluentEndpoints` of a project needs that project's `AddFluentEndpoints()` first, and fails when the application
starts without it. See [Projects and tests](projects-and-tests.md).
