using FluentEndpoints.Validation.Tests.Helpers;
using Shouldly;

namespace FluentEndpoints.Validation.Tests;

public class MetadataTests
{
    [Fact]
    public void Describe_Lists_Metadata_In_Declaration_Order()
    {
        var validator = new TestValidator<Person>(v =>
        {
            v.RuleFor(x => x.Name)
                .Must(_ => true)
                .WithMetadata(new LengthMetadata(1, 10))
                .WithMetadata(new PatternMetadata("^a"));
            v.RuleFor(x => x.Age).Must(_ => true);
            v.RuleFor(x => x)
                .Must(_ => true)
                .WithMetadata(new FormatMetadata("custom"));
        });

        validator.Describe().ShouldBe(
        [
            new RuleDescription("Name", new LengthMetadata(1, 10)),
            new RuleDescription("Name", new PatternMetadata("^a")),
            new RuleDescription("", new FormatMetadata("custom")),
        ]);
    }

    [Fact]
    public void Member_Comparisons_Add_No_Metadata()
    {
        var validator = new TestValidator<Stock>(v =>
        {
            v.RuleFor(x => x.Quantity)
                .GreaterThan(x => x.Min)
                .GreaterThanOrEqualTo(x => x.Min)
                .LessThan(x => x.Max)
                .LessThanOrEqualTo(x => x.Max)
                .InclusiveBetween(x => x.Min, x => x.Max)
                .ExclusiveBetween(x => x.Min, x => x.Max)
                .Equal(x => x.Max)
                .NotEqual(x => x.Min);
            v.RuleFor(x => x.Reserved).GreaterThan(x => x.Limit);
            v.RuleFor(x => x.Code).LessThan(x => x.Prefix);
        });

        validator.Describe().ShouldBeEmpty();
    }

    private sealed record Person(string Name, int Age);

    private sealed record Stock(int Quantity, int Min, int Max, int? Reserved, int? Limit, string Code, string Prefix);
}
