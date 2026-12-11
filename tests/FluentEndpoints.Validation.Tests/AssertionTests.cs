using FluentEndpoints.Validation.Testing;
using Shouldly;

namespace FluentEndpoints.Validation.Tests;

public class AssertionTests
{
    private static ValidationResult Failed { get; } = new(
    [
        new ValidationError("Quantity", "'Quantity' must be greater than 0.", "GreaterThan"),
        new ValidationError("", "The order is empty."),
    ]);

    [Fact]
    public void ShouldHaveError_Passes_For_A_Matching_Error()
    {
        Failed.ShouldHaveError("Quantity", "GreaterThan");
    }

    [Fact]
    public void ShouldHaveError_Without_A_Code_Accepts_Any_Code()
    {
        Failed.ShouldHaveError("Quantity");
        Failed.ShouldHaveError("");
    }

    [Fact]
    public void ShouldHaveError_Throws_With_The_Actual_Errors()
    {
        var exception = Should.Throw<ValidationAssertionException>(() => Failed.ShouldHaveError("Name"));

        exception.Message.ShouldStartWith("Expected an error at 'Name', but the result has:");
        exception.Message.ShouldContain("Quantity: 'Quantity' must be greater than 0. (GreaterThan)");
        exception.Message.ShouldContain(": The order is empty.");
        exception.Message.ShouldNotContain("The order is empty. (");
    }

    [Fact]
    public void ShouldHaveError_Throws_When_The_Code_Differs()
    {
        var exception = Should.Throw<ValidationAssertionException>(
            () => Failed.ShouldHaveError("Quantity", "NotEmpty"));

        exception.Message.ShouldStartWith("Expected an error at 'Quantity' with code 'NotEmpty', but");
    }

    [Fact]
    public void ShouldHaveError_Throws_For_A_Valid_Result()
    {
        var exception = Should.Throw<ValidationAssertionException>(
            () => ValidationResult.Success.ShouldHaveError("Name"));

        exception.Message.ShouldBe("Expected an error at 'Name', but the result has no errors.");
    }

    [Fact]
    public void ShouldNotHaveErrorFor_Passes_When_The_Path_Is_Clean()
    {
        Failed.ShouldNotHaveErrorFor("Name");
        ValidationResult.Success.ShouldNotHaveErrorFor("Name");
    }

    [Fact]
    public void ShouldNotHaveErrorFor_Throws_When_The_Path_Failed()
    {
        var exception = Should.Throw<ValidationAssertionException>(() => Failed.ShouldNotHaveErrorFor("Quantity"));

        exception.Message.ShouldStartWith("Expected no error at 'Quantity', but the result has:");
        exception.Message.ShouldContain("Quantity: 'Quantity' must be greater than 0. (GreaterThan)");
    }

    [Fact]
    public void Assertions_Reject_Null_Arguments()
    {
        Should.Throw<ArgumentNullException>(() => Failed.ShouldHaveError(null!));
        Should.Throw<ArgumentNullException>(() => Failed.ShouldNotHaveErrorFor(null!));
        Should.Throw<ArgumentNullException>(() => ((ValidationResult)null!).ShouldHaveError("Name"));
        Should.Throw<ArgumentNullException>(() => ((ValidationResult)null!).ShouldNotHaveErrorFor("Name"));
    }

    [Fact]
    public void Assertions_Match_The_Path_Exactly()
    {
        var result = new ValidationResult([new ValidationError("Home.City", "m", "NotEmpty")]);

        result.ShouldNotHaveErrorFor("Home");
        result.ShouldNotHaveErrorFor("home.city");
        Should.Throw<ValidationAssertionException>(() => result.ShouldHaveError("Home"));
        Should.Throw<ValidationAssertionException>(() => result.ShouldHaveError("home.city"));
        Should.Throw<ValidationAssertionException>(() => result.ShouldNotHaveErrorFor("Home.City"));
    }

    [Fact]
    public async Task Assertions_Work_On_A_Validator_Result()
    {
        var validator = new InlineValidator<Order>(r => r.RuleFor(x => x.Quantity).GreaterThan(0));

        var result = await validator.ValidateAsync(new Order(0), TestContext.Current.CancellationToken);

        result.ShouldHaveError("Quantity", "GreaterThan");
        result.ShouldNotHaveErrorFor("Name");
    }

    private sealed record Order(int Quantity);
}
