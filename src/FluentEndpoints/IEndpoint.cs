namespace FluentEndpoints;

/// <summary>
/// A minimal API endpoint: a class that declares its route in <see cref="Map"/> and handles requests in an instance
/// <c>Handle</c> method. <c>AddFluentEndpoints()</c> registers every such class as a transient service, and
/// <c>MapFluentEndpoints()</c> maps them.
/// </summary>
/// <remarks>
/// Services reach an endpoint through its constructor. <c>Handle</c> is public and not static; its parameters bind
/// as in a minimal API handler. A custom type binds from a route, query or header value only through
/// <see cref="IParsable{TSelf}"/>, and from the whole request only through
/// <see cref="Microsoft.AspNetCore.Http.IBindableFromHttpContext{TSelf}"/>.
/// </remarks>
/// <example>
/// <code><![CDATA[
/// sealed class GetOrder(IOrders orders) : IEndpoint
/// {
///     public static void Map(IEndpointBuilder builder)
///         => builder.MapGet("/orders/{id}");
///
///     public async Task<Results<Ok<Order>, NotFound>> Handle(int id)
///         => await orders.Find(id) is { } order ? TypedResults.Ok(order) : TypedResults.NotFound();
/// }
/// ]]></code>
/// </example>
public interface IEndpoint
{
    /// <summary>
    /// Declares the route of the endpoint; call one of the <c>Map*</c> methods on <paramref name="builder"/>.
    /// </summary>
    static abstract void Map(IEndpointBuilder builder);
}
