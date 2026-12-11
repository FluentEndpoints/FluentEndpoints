namespace FluentEndpoints.Tests.Models;

sealed record Stock(Dictionary<string, int> Counts, Item[] Items);
