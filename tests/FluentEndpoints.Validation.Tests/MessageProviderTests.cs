using System.Collections.Immutable;
using System.Globalization;
using FluentEndpoints.Validation.Tests.Helpers;
using Shouldly;

namespace FluentEndpoints.Validation.Tests;

public class MessageProviderTests
{
    private static readonly Item Invalid = new("", 0, new DateOnly(2026, 1, 1));

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Provider_Message_Replaces_A_Default_By_Error_Code()
    {
        var validator = new TestValidator<Item>(v => v.RuleFor(x => x.Name).NotEmpty());
        var services = Services(("NotEmpty", "'{PropertyName}' fehlt."));

        var result = await validator.WithServices(services).ValidateAsync(Invalid, CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Name", "'Name' fehlt.", "NotEmpty")]);
    }

    [Fact]
    public async Task Explicit_Message_Wins_Over_The_Provider()
    {
        var validator = new TestValidator<Item>(v =>
        {
            v.RuleFor(x => x.Name)
                .NotEmpty()
                .WithMessage("custom");
            v.RuleFor(x => x.Quantity)
                .GreaterThan(5)
                .WithMessage((_, value) => $"got {value}");
        });
        var services = Services(("NotEmpty", "fehlt"), ("GreaterThan", "zu klein"));

        var result = await validator.WithServices(services).ValidateAsync(Invalid, CancellationToken);

        result.Errors.Select(e => e.Message).ShouldBe(["custom", "got 0"]);
        services.Resolutions.ShouldBe(0);
    }

    [Fact]
    public async Task Unknown_Code_Keeps_The_Default()
    {
        var validator = new TestValidator<Item>(v => v.RuleFor(x => x.Name).NotEmpty());
        var services = Services(("NotNull", "'{PropertyName}' fehlt."));

        var result = await validator.WithServices(services).ValidateAsync(Invalid, CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Name", "'Name' must not be empty.", "NotEmpty")]);
    }

    [Fact]
    public async Task Without_Services_Defaults_Are_Used()
    {
        var validator = new TestValidator<Item>(v =>
        {
            v.RuleFor(x => x.Name).NotEmpty();
            v.RuleFor(x => x.Quantity).GreaterThan(5);
        });

        var result = await validator.ValidateAsync(Invalid, CancellationToken);

        result.Errors
            .Select(e => e.Message)
            .ShouldBe(["'Name' must not be empty.", "'Quantity' must be greater than 5."]);
    }

    [Fact]
    public async Task Custom_Error_Code_Uses_The_Provider()
    {
        var validator = new TestValidator<Item>(v =>
            v.RuleFor(x => x.Name)
                .Must(value => value.Length == 8)
                .WithErrorCode("Sku"));
        var services = Services(("Sku", "'{PropertyName}' ist keine SKU."));

        var result = await validator.WithServices(services).ValidateAsync(Invalid, CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Name", "'Name' ist keine SKU.", "Sku")]);
    }

    [Fact]
    public async Task Provider_Templates_Get_The_Default_Arguments()
    {
        var validator = new TestValidator<Item>(v =>
        {
            v.RuleFor(x => x.Quantity).GreaterThan(5);
            v.RuleFor(x => x.Quantity).InclusiveBetween(1, 10);
        });
        var services = Services(("GreaterThan", "'{PropertyName}' > {limit}"), ("InclusiveBetween", "{to}..{from}"));

        var result = await validator.WithServices(services).ValidateAsync(Invalid, CancellationToken);

        result.Errors.Select(e => e.Message).ShouldBe(["'Quantity' > 5", "10..1"]);
    }

    [Fact]
    public async Task Provider_Templates_Get_The_Default_Arguments_After_A_Default_Text()
    {
        var validator = new TestValidator<Item>(v =>
            v.RuleFor(x => x.Quantity)
                .GreaterThan(5)
                .WithDefaultMessage("too small"));
        var services = Services(("GreaterThan", "'{PropertyName}' > {limit}"));

        var withoutProvider = await validator.ValidateAsync(Invalid, CancellationToken);
        var withProvider = await validator.WithServices(services).ValidateAsync(Invalid, CancellationToken);

        withoutProvider.Errors.ShouldBe([new ValidationError("Quantity", "too small", "GreaterThan")]);
        withProvider.Errors.ShouldBe([new ValidationError("Quantity", "'Quantity' > 5", "GreaterThan")]);
    }

    [Fact]
    public async Task Provider_Templates_Get_The_Member_Names()
    {
        var validator = new TestValidator<Stock>(v =>
        {
            v.RuleFor(x => x.Quantity).GreaterThan(x => x.MinQuantity);
            v.RuleFor(x => x.Quantity).InclusiveBetween(x => x.MinQuantity, x => x.MaxQuantity);
        });
        var services = Services(("GreaterThan", "'{PropertyName}' > {limit}"), ("InclusiveBetween", "{to}..{from}"));

        var result = await validator.WithServices(services).ValidateAsync(new Stock(0, 1, 10), CancellationToken);

        result.Errors.Select(e => e.Message).ShouldBe(["'Quantity' > Min Quantity", "Max Quantity..Min Quantity"]);
    }

    [Fact]
    public async Task Provider_Arguments_Use_RuleArgument_Format()
    {
        var culture = CultureInfo.CurrentCulture;
        var validator = new TestValidator<Item>(v => v.RuleFor(x => x.Date).GreaterThan(new DateOnly(2026, 1, 31)));
        var bound = validator.WithServices(Services(("GreaterThan", "{limit}")));
        ValidationResult result;

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            result = await bound.ValidateAsync(Invalid, CancellationToken);
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }

        result.Errors.Single().Message.ShouldBe("2026-01-31");
    }

    [Fact]
    public async Task Provider_Text_With_Unknown_Placeholders_Is_Kept_As_Written()
    {
        var validator = new TestValidator<Item>(v => v.RuleFor(x => x.Name).NotEmpty());
        var services = Services(("NotEmpty", "'{PropertyName}' fehlt. {limt} {2} {"));

        var result = await validator.WithServices(services).ValidateAsync(Invalid, CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Name", "'Name' fehlt. {limt} {2} {", "NotEmpty")]);
    }

    [Fact]
    public async Task Provider_Format_The_Value_Rejects_Keeps_The_Placeholder_As_Written()
    {
        var validator = new TestValidator<Item>(v => v.RuleFor(x => x.Quantity).GreaterThan(5));
        var services = Services(("GreaterThan", "'{PropertyName}' muss groesser als {limit:Q} sein."));

        var result = await validator.WithServices(services).ValidateAsync(Invalid, CancellationToken);

        result.Errors.Single().Message.ShouldBe("'Quantity' muss groesser als {limit:Q} sein.");
    }

    [Fact]
    public async Task Provider_Text_Follows_The_Template_Grammar()
    {
        var validator = new TestValidator<Item>(v => v.RuleFor(x => x.Quantity).GreaterThan(5));
        var services = Services((
            "GreaterThan",
            "{PropertyName} > {limit:N2}; {{limit}} {{PropertyName}} {0} {Name} {\"a\":{\"b\":1}} {limit,5} {{x}} {"));

        var result = await validator.WithServices(services).ValidateAsync(Invalid, CancellationToken);

        result.Errors
            .Single()
            .Message
            .ShouldBe("Quantity > 5.00; {limit} {PropertyName} {0} {Name} {\"a\":{\"b\":1}} {limit,5} {{x}} {");
    }

    [Theory]
    [InlineData("{", "}", "}")]
    [InlineData("{", "}}", "}}")]
    [InlineData("{a", "}", "}")]
    [InlineData("{", "{limit}", "5")]
    public async Task Provider_Text_Of_Thousands_Of_Open_Braces_Is_Written_Exactly(
        string repeated,
        string end,
        string expectedEnd)
    {
        var braces = string.Concat(Enumerable.Repeat(repeated, 100_000));
        var validator = new TestValidator<Item>(v => v.RuleFor(x => x.Quantity).GreaterThan(5));
        var services = Services(("GreaterThan", braces + end));

        var result = await validator.WithServices(services).ValidateAsync(Invalid, CancellationToken);

        result.Errors.Single().Message.ShouldBe(braces + expectedEnd);
    }

    [Fact]
    public async Task Provider_Text_Reads_A_Computed_Name_Only_When_It_Shows_It()
    {
        var calls = 0;
        var validator = new TestValidator<Item>(v =>
            v.RuleFor(x => x.Quantity)
                .GreaterThan(5)
                .LessThan(-1)
                .WithName(x =>
                {
                    calls++;
                    return x.Name;
                }));
        var services = Services(("GreaterThan", "'{PropertyName}' > {limit}"), ("LessThan", "< {limit}"));

        var result = await validator
            .WithServices(services)
            .ValidateAsync(Invalid with { Name = "pen" }, CancellationToken);

        result.Errors.Select(e => e.Message).ShouldBe(["'pen' > 5", "< -1"]);
        calls.ShouldBe(1);
    }

    [Fact]
    public async Task Provider_Text_Escapes_The_Name_Placeholder()
    {
        var validator = new TestValidator<Item>(v => v.RuleFor(x => x.Name).NotEmpty());
        var services = Services(("NotEmpty", "{{PropertyName}} = '{PropertyName}'"));

        var result = await validator.WithServices(services).ValidateAsync(Invalid, CancellationToken);

        result.Errors.Single().Message.ShouldBe("{PropertyName} = 'Name'");
    }

    [Fact]
    public async Task Provider_Is_Resolved_Only_On_Failures()
    {
        var validator = new TestValidator<Item>(v =>
        {
            v.RuleFor(x => x.Name).NotEmpty();
            v.RuleFor(x => x.Quantity).GreaterThan(5);
            v.RuleFor(x => x.Quantity).InclusiveBetween(1, 10);
        });
        var services = Services(("NotEmpty", "fehlt"));
        var bound = validator.WithServices(services);

        await bound.ValidateAsync(new Item("pen", 7, new DateOnly(2026, 1, 1)), CancellationToken);
        var afterValidCall = services.Resolutions;
        var result = await bound.ValidateAsync(Invalid, CancellationToken);

        afterValidCall.ShouldBe(0);
        result.Errors.Count.ShouldBe(3);
        services.Resolutions.ShouldBe(3);
    }

    [Fact]
    public async Task Presence_Rule_With_A_Factory_Message_Takes_The_Provider_Text_On_Null()
    {
        var validator = new TestValidator<Item>(v =>
            v.RuleFor(x => x.Note)
                .NotNull()
                .WithMessage((_, value) => $"got {value}"));
        var services = Services(("NotNull", "'{PropertyName}' fehlt."));

        var result = await validator.WithServices(services).ValidateAsync(Invalid, CancellationToken);

        result.Errors.ShouldBe([new ValidationError("Note", "'Note' fehlt.", "NotNull")]);
    }

    [Fact]
    public async Task Provider_Comes_From_The_Services_Each_Rule_Runs_With()
    {
        var inner = new TestValidator<Item>(v => v.RuleFor(x => x.Name).NotEmpty());
        var validator = new TestValidator<Item>(v =>
        {
            v.Include(inner.WithServices(Services(("NotEmpty", "'{PropertyName}' fehlt."))));
            v.Include(inner.WithServices(Services(("NotEmpty", "'{PropertyName}' manque."))));
            v.RuleFor(x => x.Name).NotEmpty();
        });

        var result = await validator.ValidateAsync(Invalid, CancellationToken);

        result.Errors.Select(e => e.Message).ShouldBe(["'Name' fehlt.", "'Name' manque.", "'Name' must not be empty."]);
    }

    [Theory]
    [MemberData(nameof(BuiltInFormats))]
    public async Task Provider_Format_Of_Each_Built_In_Rule_Reproduces_Its_Default(
        string rule,
        string errorCode,
        string format)
    {
        var validator = new TestValidator<Sample>(BuiltInRules[rule]);
        var expected = (await validator.ValidateAsync(Failing, CancellationToken)).Errors.Single();
        var services = Services((errorCode, format));

        var result = await validator.WithServices(services).ValidateAsync(Failing, CancellationToken);

        result.Errors.ShouldBe([expected]);
        expected.ErrorCode.ShouldBe(errorCode);
        services.Resolutions.ShouldBe(1);
    }

    public static TheoryData<string, string, string> BuiltInFormats => new()
    {
        { "NotNull", "NotNull", "'{PropertyName}' is required." },
        { "NotEmpty", "NotEmpty", "'{PropertyName}' must not be empty." },
        { "Null", "Null", "'{PropertyName}' must be empty." },
        { "Empty", "Empty", "'{PropertyName}' must be empty." },
        { "MinLength string", "MinLength", "'{PropertyName}' must be at least {min} characters long." },
        { "MaxLength string", "MaxLength", "'{PropertyName}' must be at most {max} characters long." },
        { "Length string", "Length", "'{PropertyName}' must be between {min} and {max} characters long." },
        { "MinLength collection", "MinLength", "'{PropertyName}' must contain at least {min} items." },
        { "MaxLength collection", "MaxLength", "'{PropertyName}' must contain at most {max} items." },
        { "Length collection", "Length", "'{PropertyName}' must contain between {min} and {max} items." },
        { "Matches", "Matches", "'{PropertyName}' is not in the correct format." },
        { "EmailAddress", "EmailAddress", "'{PropertyName}' is not a valid email address." },
        {
            "PrecisionScale",
            "PrecisionScale",
            "'{PropertyName}' must have at most {precision} digits, with allowance for {scale} decimals."
        },
        { "GreaterThan", "GreaterThan", "'{PropertyName}' must be greater than {limit}." },
        {
            "GreaterThanOrEqualTo",
            "GreaterThanOrEqualTo",
            "'{PropertyName}' must be greater than or equal to {limit}."
        },
        { "LessThan", "LessThan", "'{PropertyName}' must be less than {limit}." },
        { "LessThanOrEqualTo", "LessThanOrEqualTo", "'{PropertyName}' must be less than or equal to {limit}." },
        { "InclusiveBetween", "InclusiveBetween", "'{PropertyName}' must be between {from} and {to}." },
        { "ExclusiveBetween", "ExclusiveBetween", "'{PropertyName}' must be between {from} and {to} (exclusive)." },
        { "GreaterThan member", "GreaterThan", "'{PropertyName}' must be greater than '{limit}'." },
        {
            "GreaterThanOrEqualTo member",
            "GreaterThanOrEqualTo",
            "'{PropertyName}' must be greater than or equal to '{limit}'."
        },
        { "LessThan member", "LessThan", "'{PropertyName}' must be less than '{limit}'." },
        {
            "LessThanOrEqualTo member",
            "LessThanOrEqualTo",
            "'{PropertyName}' must be less than or equal to '{limit}'."
        },
        { "InclusiveBetween members", "InclusiveBetween", "'{PropertyName}' must be between '{from}' and '{to}'." },
        {
            "ExclusiveBetween members",
            "ExclusiveBetween",
            "'{PropertyName}' must be between '{from}' and '{to}' (exclusive)."
        },
        { "Equal", "Equal", "'{PropertyName}' must be equal to '{value}'." },
        { "NotEqual", "NotEqual", "'{PropertyName}' must not be equal to '{value}'." },
        { "Equal member", "Equal", "'{PropertyName}' must be equal to '{value}'." },
        { "NotEqual member", "NotEqual", "'{PropertyName}' must not be equal to '{value}'." },
        { "IsInEnum", "IsInEnum", "'{PropertyName}' must be a defined {enumName} value." },
        { "IsEnumName", "IsEnumName", "'{PropertyName}' must be a defined {enumName} name." },
        { "MinLength array", "MinLength", "'{PropertyName}' must contain at least {min} items." },
        { "MaxLength array", "MaxLength", "'{PropertyName}' must contain at most {max} items." },
        { "Length array", "Length", "'{PropertyName}' must contain between {min} and {max} items." },
        { "GreaterThan string", "GreaterThan", "'{PropertyName}' must be greater than {limit}." },
        {
            "GreaterThanOrEqualTo string",
            "GreaterThanOrEqualTo",
            "'{PropertyName}' must be greater than or equal to {limit}."
        },
        { "LessThan string", "LessThan", "'{PropertyName}' must be less than {limit}." },
        {
            "LessThanOrEqualTo string",
            "LessThanOrEqualTo",
            "'{PropertyName}' must be less than or equal to {limit}."
        },
        { "InclusiveBetween string", "InclusiveBetween", "'{PropertyName}' must be between {from} and {to}." },
        {
            "ExclusiveBetween string",
            "ExclusiveBetween",
            "'{PropertyName}' must be between {from} and {to} (exclusive)."
        },
        { "GreaterThan string member", "GreaterThan", "'{PropertyName}' must be greater than '{limit}'." },
        {
            "GreaterThanOrEqualTo string member",
            "GreaterThanOrEqualTo",
            "'{PropertyName}' must be greater than or equal to '{limit}'."
        },
        { "LessThan string member", "LessThan", "'{PropertyName}' must be less than '{limit}'." },
        {
            "LessThanOrEqualTo string member",
            "LessThanOrEqualTo",
            "'{PropertyName}' must be less than or equal to '{limit}'."
        },
        {
            "InclusiveBetween string members",
            "InclusiveBetween",
            "'{PropertyName}' must be between '{from}' and '{to}'."
        },
        {
            "ExclusiveBetween string members",
            "ExclusiveBetween",
            "'{PropertyName}' must be between '{from}' and '{to}' (exclusive)."
        },
        { "GreaterThan nullable member", "GreaterThan", "'{PropertyName}' must be greater than '{limit}'." },
        {
            "GreaterThanOrEqualTo nullable member",
            "GreaterThanOrEqualTo",
            "'{PropertyName}' must be greater than or equal to '{limit}'."
        },
        { "LessThan nullable member", "LessThan", "'{PropertyName}' must be less than '{limit}'." },
        {
            "LessThanOrEqualTo nullable member",
            "LessThanOrEqualTo",
            "'{PropertyName}' must be less than or equal to '{limit}'."
        },
        {
            "InclusiveBetween nullable members",
            "InclusiveBetween",
            "'{PropertyName}' must be between '{from}' and '{to}'."
        },
        {
            "ExclusiveBetween nullable members",
            "ExclusiveBetween",
            "'{PropertyName}' must be between '{from}' and '{to}' (exclusive)."
        },
        { "Equal nullable member", "Equal", "'{PropertyName}' must be equal to '{value}'." },
        { "NotEqual nullable member", "NotEqual", "'{PropertyName}' must not be equal to '{value}'." },
    };

    private static readonly Sample Failing = new(
        Text: "abc",
        Blank: "",
        Missing: null,
        Items: [1, 2, 3],
        Amount: 1.234m,
        Number: 5,
        Floor: 1,
        Low: 10,
        High: 20,
        Day: (DayOfWeek)99,
        Codes: [1, 2, 3],
        Upper: "m",
        Top: "z",
        Lower: "a",
        OptionalLow: 10,
        OptionalHigh: 20,
        OptionalFloor: 1,
        OptionalSame: 5);

    private static readonly Dictionary<string, Action<TestValidator<Sample>>> BuiltInRules = new()
    {
        ["NotNull"] = v => v.RuleFor(x => x.Missing).NotNull(),
        ["NotEmpty"] = v => v.RuleFor(x => x.Blank).NotEmpty(),
        ["Null"] = v => v.RuleFor(x => x.Text).Null(),
        ["Empty"] = v => v.RuleFor(x => x.Text).Empty(),
        ["MinLength string"] = v => v.RuleFor(x => x.Text).MinLength(5),
        ["MaxLength string"] = v => v.RuleFor(x => x.Text).MaxLength(2),
        ["Length string"] = v => v.RuleFor(x => x.Text).Length(5, 9),
        ["MinLength collection"] = v => v.RuleFor(x => x.Items).MinLength(5),
        ["MaxLength collection"] = v => v.RuleFor(x => x.Items).MaxLength(2),
        ["Length collection"] = v => v.RuleFor(x => x.Items).Length(5, 9),
        ["Matches"] = v => v.RuleFor(x => x.Text).Matches("^x$"),
        ["EmailAddress"] = v => v.RuleFor(x => x.Text).EmailAddress(),
        ["PrecisionScale"] = v => v.RuleFor(x => x.Amount).PrecisionScale(4, 2),
        ["GreaterThan"] = v => v.RuleFor(x => x.Number).GreaterThan(7),
        ["GreaterThanOrEqualTo"] = v => v.RuleFor(x => x.Number).GreaterThanOrEqualTo(7),
        ["LessThan"] = v => v.RuleFor(x => x.Number).LessThan(3),
        ["LessThanOrEqualTo"] = v => v.RuleFor(x => x.Number).LessThanOrEqualTo(3),
        ["InclusiveBetween"] = v => v.RuleFor(x => x.Number).InclusiveBetween(7, 9),
        ["ExclusiveBetween"] = v => v.RuleFor(x => x.Number).ExclusiveBetween(7, 9),
        ["GreaterThan member"] = v => v.RuleFor(x => x.Number).GreaterThan(x => x.Low),
        ["GreaterThanOrEqualTo member"] = v => v.RuleFor(x => x.Number).GreaterThanOrEqualTo(x => x.Low),
        ["LessThan member"] = v => v.RuleFor(x => x.Number).LessThan(x => x.Floor),
        ["LessThanOrEqualTo member"] = v => v.RuleFor(x => x.Number).LessThanOrEqualTo(x => x.Floor),
        ["InclusiveBetween members"] = v => v.RuleFor(x => x.Number).InclusiveBetween(x => x.Low, x => x.High),
        ["ExclusiveBetween members"] = v => v.RuleFor(x => x.Number).ExclusiveBetween(x => x.Low, x => x.High),
        ["Equal"] = v => v.RuleFor(x => x.Number).Equal(7),
        ["NotEqual"] = v => v.RuleFor(x => x.Number).NotEqual(5),
        ["Equal member"] = v => v.RuleFor(x => x.Number).Equal(x => x.Low),
        ["NotEqual member"] = v => v.RuleFor(x => x.Floor).NotEqual(x => x.Floor),
        ["IsInEnum"] = v => v.RuleFor(x => x.Day).IsInEnum(),
        ["IsEnumName"] = v => v.RuleFor(x => x.Text).IsEnumName(typeof(DayOfWeek)),
        ["MinLength array"] = v => v.RuleFor(x => x.Codes).MinLength(5),
        ["MaxLength array"] = v => v.RuleFor(x => x.Codes).MaxLength(2),
        ["Length array"] = v => v.RuleFor(x => x.Codes).Length(5, 9),
        ["GreaterThan string"] = v => v.RuleFor(x => x.Text).GreaterThan("m"),
        ["GreaterThanOrEqualTo string"] = v => v.RuleFor(x => x.Text).GreaterThanOrEqualTo("m"),
        ["LessThan string"] = v => v.RuleFor(x => x.Text).LessThan("a"),
        ["LessThanOrEqualTo string"] = v => v.RuleFor(x => x.Text).LessThanOrEqualTo("a"),
        ["InclusiveBetween string"] = v => v.RuleFor(x => x.Text).InclusiveBetween("m", "z"),
        ["ExclusiveBetween string"] = v => v.RuleFor(x => x.Text).ExclusiveBetween("m", "z"),
        ["GreaterThan string member"] = v => v.RuleFor(x => x.Text).GreaterThan(x => x.Upper),
        ["GreaterThanOrEqualTo string member"] = v => v.RuleFor(x => x.Text).GreaterThanOrEqualTo(x => x.Upper),
        ["LessThan string member"] = v => v.RuleFor(x => x.Text).LessThan(x => x.Lower),
        ["LessThanOrEqualTo string member"] = v => v.RuleFor(x => x.Text).LessThanOrEqualTo(x => x.Lower),
        ["InclusiveBetween string members"] = v => v.RuleFor(x => x.Text).InclusiveBetween(x => x.Upper, x => x.Top),
        ["ExclusiveBetween string members"] = v => v.RuleFor(x => x.Text).ExclusiveBetween(x => x.Upper, x => x.Top),
        ["GreaterThan nullable member"] = v => v.RuleFor(x => x.Number).GreaterThan(x => x.OptionalLow),
        ["GreaterThanOrEqualTo nullable member"] = v =>
            v.RuleFor(x => x.Number).GreaterThanOrEqualTo(x => x.OptionalLow),
        ["LessThan nullable member"] = v => v.RuleFor(x => x.Number).LessThan(x => x.OptionalFloor),
        ["LessThanOrEqualTo nullable member"] = v => v.RuleFor(x => x.Number).LessThanOrEqualTo(x => x.OptionalFloor),
        ["InclusiveBetween nullable members"] = v =>
            v.RuleFor(x => x.Number).InclusiveBetween(x => x.OptionalLow, x => x.OptionalHigh),
        ["ExclusiveBetween nullable members"] = v =>
            v.RuleFor(x => x.Number).ExclusiveBetween(x => x.OptionalLow, x => x.OptionalHigh),
        ["Equal nullable member"] = v => v.RuleFor(x => x.Number).Equal(x => x.OptionalLow),
        ["NotEqual nullable member"] = v => v.RuleFor(x => x.Number).NotEqual(x => x.OptionalSame),
    };

    private static ServiceProviderStub Services(params (string Code, string Text)[] messages) =>
        new(new MessageProvider(messages.ToDictionary(message => message.Code, message => message.Text)));

    private sealed record Item(string Name, int Quantity, DateOnly Date, string? Note = null);

    private sealed record Stock(int Quantity, int MinQuantity, int MaxQuantity);

    private sealed record Sample(
        string Text,
        string Blank,
        string? Missing,
        List<int> Items,
        decimal Amount,
        int Number,
        int Floor,
        int Low,
        int High,
        DayOfWeek Day,
        ImmutableArray<int> Codes,
        string Upper,
        string Top,
        string Lower,
        int? OptionalLow,
        int? OptionalHigh,
        int? OptionalFloor,
        int? OptionalSame);

    private sealed class MessageProvider(Dictionary<string, string> messages) : IValidationMessageProvider
    {
        public string? GetMessage(string errorCode) => messages.GetValueOrDefault(errorCode);
    }
}
