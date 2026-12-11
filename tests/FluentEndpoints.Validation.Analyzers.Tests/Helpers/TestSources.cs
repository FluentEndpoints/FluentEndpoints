using Microsoft.CodeAnalysis;

namespace FluentEndpoints.Validation.Analyzers.Tests.Helpers;

internal static class TestSources
{
    public const string Header = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Threading;
        using System.Threading.Tasks;
        using FluentEndpoints.Validation;

        public sealed record Address(string City);

        public sealed record Person(string Name, Address Address, List<string> Tags)
        {
            public static readonly Person Empty = new("", new Address(""), []);
        }

        public static class PersonExtensions
        {
            extension(Person person)
            {
                public string Upper => person.Name.ToUpperInvariant();
            }
        }

        public sealed record Period(int Start, int End);

        public sealed record Booking(int Start, int End, int Max, Period Period);

        public sealed record Parcel(object Payload, int? Weight, string? Label, int Count, Guid Id, List<int?> Scores);

        """;

    public static string Validator(string body, string model = "Person") => Header + $$"""
        public sealed class {{model}}Validator : Validator<{{model}}>
        {
            public {{model}}Validator()
            {
                {{body}}
            }
        }
        """;

    public static string TextOf(Diagnostic diagnostic) =>
        diagnostic.Location.SourceTree!.GetText().ToString(diagnostic.Location.SourceSpan);
}
