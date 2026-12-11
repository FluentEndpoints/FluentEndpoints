using FluentEndpoints.Validation.Analyzers.Tests.Helpers;
using Shouldly;
using static FluentEndpoints.Validation.Analyzers.Tests.Helpers.TestSources;

namespace FluentEndpoints.Validation.Analyzers.Tests;

public class ValidatorDependencyAnalyzerTests
{
    [Fact]
    public async Task Validator_Taking_IValidator_Reports_FE1005()
    {
        var diagnostics = await AnalyzerRunner.RunAsync(Header + """
            public sealed class PersonRules : Validator<Person>
            {
                public PersonRules(IValidator<Address> address) =>
                    RuleFor(x => x.Address).SetValidator(address);
            }
            """);

        var diagnostic = diagnostics.ShouldHaveSingleItem();
        diagnostic.Id.ShouldBe("FE1005");
        TextOf(diagnostic).ShouldBe("IValidator<Address> address");
        diagnostic.GetMessage().ShouldBe(
            "Constructor parameter 'address' takes 'IValidator<Address>', which AddValidator registers as scoped, "
            + "into a singleton validator; take 'Validator<Address>' or the validator class instead");
    }

    [Fact]
    public async Task Validator_Taking_A_Validator_Class_Has_No_Diagnostics()
    {
        var diagnostics = await AnalyzerRunner.RunAsync(Header + """
            public sealed class AddressValidator : Validator<Address>;

            public sealed class PersonRules : Validator<Person>
            {
                public PersonRules(Validator<Address> address, AddressValidator rules)
                {
                    RuleFor(x => x.Address).SetValidator(address);
                    RuleFor(x => x.Address).SetValidator(rules);
                }
            }
            """);

        diagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task Class_That_Is_Not_A_Validator_Has_No_Diagnostics()
    {
        var diagnostics = await AnalyzerRunner.RunAsync(Header + """
            public sealed class PersonHandler
            {
                public PersonHandler(IValidator<Address> address)
                {
                }
            }
            """);

        diagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task Abstract_Validator_Has_No_Diagnostics()
    {
        var diagnostics = await AnalyzerRunner.RunAsync(Header + """
            public abstract class PersonRulesBase : Validator<Person>
            {
                protected PersonRulesBase(IValidator<Address> address)
                {
                }

                public PersonRulesBase(IValidator<Address> address, int _)
                {
                }
            }
            """);

        diagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task Validator_With_A_Non_Public_Constructor_Has_No_Diagnostics()
    {
        var diagnostics = await AnalyzerRunner.RunAsync(Header + """
            public sealed class PersonRules : Validator<Person>
            {
                internal PersonRules(IValidator<Address> address)
                {
                }
            }
            """);

        diagnostics.ShouldBeEmpty();
    }
}
