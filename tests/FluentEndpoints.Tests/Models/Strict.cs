namespace FluentEndpoints.Tests.Models;

sealed class Strict
{
    public required string Name { get; init; }

    public int Count { get; init; }
}
