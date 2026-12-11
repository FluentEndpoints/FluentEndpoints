using Shouldly;

namespace FluentEndpoints.Validation.Tests;

public class ValidationResultTests
{
    [Fact]
    public void Success_Is_Valid_And_Empty()
    {
        ValidationResult.Success.IsValid.ShouldBeTrue();
        ValidationResult.Success.Errors.ShouldBeEmpty();
    }

    [Fact]
    public void Result_Copies_Errors_And_Keeps_Their_Order()
    {
        List<ValidationError> errors = [new("Name", "a"), new("Age", "b", "Code")];

        var result = new ValidationResult(errors);
        errors.Clear();

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldBe(
        [
            new ValidationError("Name", "a"),
            new ValidationError("Age", "b", "Code"),
        ]);
    }

    [Fact]
    public void ToDictionary_Groups_Messages_By_Path_In_Order_Of_First_Failure()
    {
        var result = new ValidationResult(
        [
            new ValidationError("Name", "n1"),
            new ValidationError("Age", "a1"),
            new ValidationError("Name", "n2"),
            new ValidationError("", "root"),
        ]);

        var dictionary = result.ToDictionary();

        dictionary.Keys.ShouldBe(["Name", "Age", ""]);
        dictionary["Name"].ShouldBe(["n1", "n2"]);
        dictionary["Age"].ShouldBe(["a1"]);
        dictionary[""].ShouldBe(["root"]);
    }
}
