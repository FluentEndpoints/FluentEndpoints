# Validation

`FluentEndpoints.Validation` describes the rules of a type in code, in a validator class. It knows nothing about HTTP:
a validator runs in a console application or a test as well as in an endpoint. In a project that references both
packages, the generated request delegate runs the validator of each `Handle` parameter before the endpoint is created,
and answers 400 when a rule fails.

This page has three parts: [writing validators](#writing-validators), [validators and dependency
injection](#validators-and-dependency-injection), and [validation in endpoints](#validation-in-endpoints).

The blocks of this page assume a web project's implicit usings plus these usings:

```csharp
using FluentEndpoints;
using FluentEndpoints.Validation;
using Microsoft.Extensions.Options;
using System.Text.RegularExpressions;
```

Statement blocks use the application's `WebApplicationBuilder`, `builder`. Every endpoint of the examples lives in
the namespace `Shop.Endpoints`.

## Writing validators

A validator derives from `Validator<T>` and declares its rules in its constructor:

```csharp
sealed record Customer(string Name, string? Email, int Age);

sealed class CustomerValidator : Validator<Customer>
{
    public CustomerValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MaxLength(100);
        RuleFor(x => x.Email).EmailAddress();
        RuleFor(x => x.Age).InclusiveBetween(18, 130);
    }
}
```

`RuleFor` starts a chain on one member, and every rule after it checks that member. `ValidateAsync` runs the rules and
returns a `ValidationResult`. Its `Errors` list each failure in the order it happened, as a `ValidationError` with a
`Path`, a `Message` and an `ErrorCode`, and `ToDictionary()` groups the messages by path, the shape of
`HttpValidationProblemDetails.Errors`:

```csharp
static class CustomerCheck
{
    public static async Task RunAsync()
    {
        var result = await new CustomerValidator().ValidateAsync(new Customer("", "ada", 12));

        foreach (var error in result.Errors)
        {
            Console.WriteLine($"{error.Path}: {error.Message} ({error.ErrorCode})");
        }
    }
}
```

```text
Name: 'Name' must not be empty. (NotEmpty)
Email: 'Email' is not a valid email address. (EmailAddress)
Age: 'Age' must be between 18 and 130. (InclusiveBetween)
```

A valid object gives a result whose `IsValid` is `true` and whose `Errors` are empty. A validator that only runs
synchronous rules completes `ValidateAsync` synchronously.

After its constructor, a validator does not change, so one instance can validate on many threads at once. The first
`ValidateAsync` or `Describe()` freezes it: from then on, adding a rule, even through a builder kept from the
constructor, throws `InvalidOperationException`.

### Selectors

A selector is one level deep: it returns its parameter (`x => x`, the object itself) or one property or field of it
(`x => x.Name`). The error path and the name in messages come from the selector's source text, so any other shape,
such as `x => x.Address.City` or `x => x.Name.Trim()`, is a build error, [FE1001](diagnostics.md#fe1001). With the
analyzers off, building the validator throws `ArgumentException`, whose `ParamName` is the method's parameter that
took the selector: `selector`, or, for [another member](#comparing-with-another-member), `other`, `fromSelector` or
`toSelector`. The members of a nested object are reached through
[nested validators](#nested-objects).

`RuleFor` takes the selector text from the compiler through `[CallerArgumentExpression]`. Passing that text yourself is
[FE1002](diagnostics.md#fe1002), whose code fix removes the argument. For the same reason, a helper that wraps `RuleFor`
and forwards a selector does not compile; reuse rules through [custom rules](#custom-rules), fragments through
[`Include`](#nested-objects), and nested types through `SetValidator`.

### null

A rule does not see `null`. When the value of a chain is `null`, only `NotNull` and `NotEmpty` run, and every other
rule, `Must` and nested validators included, is skipped and counts as passed. So a chain without a presence rule
describes an optional member, and a chain that starts with `NotEmpty` a required one:

```csharp
sealed record Profile(string Name, string? Nickname);

sealed class ProfileValidator : Validator<Profile>
{
    public ProfileValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MaxLength(100);
        RuleFor(x => x.Nickname).MaxLength(50);
    }
}
```

This holds for non-nullable members too, which System.Text.Json fills with `null` by default (see [JSON
strictness](requests-and-responses.md#json-strictness)). `RuleFor` drops the `?` of a reference type, so the builder of
`Nickname` has the type `string` and a predicate never needs a `!`. `ValidateAsync(null)` throws
`ArgumentNullException`.

A nullable value type is narrowed too: the builder of an `int?` member has the type `int`, so every rule for `int`
applies to it, a custom one included, and receives the value. On such a member `NotNull()` and `Null()` come before
every other step of the chain, a rule, `Custom` or a nested validator; after one, the compiler reports CS0452,
`The type 'int' must be a reference type`. Only `StopOnFirstFailure()`, `WithName` and, on `RuleForEach`, `Where` may
come before them.
`NotEmpty` and `Empty` work at any position, so `.GreaterThan(0).NotEmpty()` fails on `null` as
`.NotEmpty().GreaterThan(0)` does:

```csharp
sealed record Review(int? Rating, int? Helpful);

sealed class ReviewValidator : Validator<Review>
{
    public ReviewValidator()
    {
        RuleFor(x => x.Rating)
            .NotNull()
            .InclusiveBetween(1, 5);
        RuleFor(x => x.Helpful).GreaterThanOrEqualTo(0);
    }
}
```

A type argument keeps the nullable type: `RuleFor<int?>(x => x.Rating)` gives a builder for `int?`, and
`RuleForEach<int?>(x => x.Ratings)` one for items of `int?`. Such a builder takes rules written for `int?` and `Must`,
but neither the presence rules nor the comparisons, and its rules still skip `null`.

A presence rule of your own is composed from `NotNull` or `NotEmpty`, for example
`NotNull().WithErrorCode("Required").WithMessage("...")`.

### Built-in rules

| Rules                                                   | Apply to                                                   |
|---------------------------------------------------------|------------------------------------------------------------|
| `NotNull()`, `Null()`                                   | reference types, and `Nullable<T>` as the first step       |
| `NotEmpty()`, `Empty()`                                 | strings, collections, `ImmutableArray<T>`, value types     |
| `MinLength(min)`, `MaxLength(max)`, `Length(min, max)`  | strings, collections and `ImmutableArray<T>`               |
| `Matches(...)`, `EmailAddress()`, `IsEnumName(type)`    | strings                                                    |
| `GreaterThan(limit)` and the other comparisons          | `IComparable<T>`                                           |
| `Equal(value)`, `NotEqual(value)`                       | any type                                                   |
| `IsInEnum()`                                            | enums                                                      |
| `PrecisionScale(precision, scale, ignoreTrailingZeros)` | `decimal`                                                  |
| `Must(predicate)`, `MustAsync(predicate)`               | any type                                                   |

A rule for a value type applies to a nullable member of that type as well, so `IsInEnum()` checks an `OrderStatus?` and
`PrecisionScale` a `decimal?`.

The comparisons are `GreaterThan`, `GreaterThanOrEqualTo`, `LessThan`, `LessThanOrEqualTo`, `InclusiveBetween(from, to)`
and `ExclusiveBetween(from, to)`. `Equal` and `NotEqual` also take an `IEqualityComparer<T>`. Every built-in rule
reports an error code equal to its name, so `GreaterThanOrEqualTo(0)` reports `GreaterThanOrEqualTo`. `Must` and
`MustAsync` report none until you give one with `WithErrorCode`.

What the rules check:

- `NotEmpty` rejects `null`, a string that is empty or whitespace, a collection without items, a `default` or empty
  `ImmutableArray<T>`, and the `default` of a value type, so `0` for an `int` and `Guid.Empty`. On a `Nullable<T>` it
  rejects a missing value and the `default`, wherever it stands in the chain. `Empty` accepts exactly what `NotEmpty`
  rejects, and `Null` fails for every value. Both are skipped for `null`, so they pass it.
- The length rules count the characters of a string and the items of a collection, and stop counting at the limit.
  `null` and a `default` `ImmutableArray<T>` pass; `NotEmpty` reports them. Bounds below 0, or a minimum above the
  maximum, throw when the validator is built.
- `Matches` takes a `Regex`, a pattern, or a pattern with `RegexOptions`. A pattern given as text matches with a timeout
  of two seconds, the default of DataAnnotations' `RegularExpressionAttribute`; a `[GeneratedRegex]` sets its own with
  `matchTimeoutMilliseconds`. With any overload, a match that times out fails the rule and ends the validation call,
  so a hostile input costs at most one timeout per call, which in an endpoint is one per validated parameter. That
  holds only for a regex that has a timeout: a `[GeneratedRegex]` without `matchTimeoutMilliseconds`, like the ones on
  this page, has none unless the application sets a default match timeout.
- `EmailAddress` performs the check of `EmailAddressAttribute`: one `@`, neither first nor last.
- The comparisons compare strings ordinally (`string.CompareOrdinal`), whatever the current culture. Reversed bounds of
  `InclusiveBetween` and `ExclusiveBetween` throw when the validator is built.
- `IsInEnum` accepts declared values, and any combination of declared flags for a `[Flags]` enum. `IsEnumName` takes
  the enum as a `Type`, `IsEnumName(typeof(OrderStatus))`, and accepts the name of a declared member, ordinally or with
  `ignoreCase: true`; numbers and combinations of names fail.
- `PrecisionScale(precision, scale)` accepts a value that fits a SQL `decimal(precision, scale)`: at most `scale` digits
  after the point and at most `precision - scale` before it. The digits after the point count as written, so `1.500`
  has three, unless `ignoreTrailingZeros` is `true`.

```csharp
enum OrderStatus { Open, Shipped }

sealed record Invoice(
    string Number,
    decimal Amount,
    string Status,
    DateOnly Issued,
    IReadOnlyList<string> Tags);

sealed partial class InvoiceValidator : Validator<Invoice>
{
    public InvoiceValidator()
    {
        RuleFor(x => x.Number).Matches(InvoiceNumber());
        RuleFor(x => x.Amount)
            .GreaterThan(0)
            .PrecisionScale(10, 2);
        RuleFor(x => x.Status).IsEnumName(typeof(OrderStatus), ignoreCase: true);
        RuleFor(x => x.Issued).GreaterThanOrEqualTo(new DateOnly(2020, 1, 1));
        RuleFor(x => x.Tags).MaxLength(5);
    }

    [GeneratedRegex(@"^INV-\d{6}$")]
    private static partial Regex InvoiceNumber();
}
```

### Comparing with another member

The comparison rules and `Equal`/`NotEqual` also take a selector of another member of the same object, read when the
rule runs:

```csharp
sealed record Booking(DateOnly CheckIn, DateOnly CheckOut, int Guests, int MinGuests, int MaxGuests);

sealed record SignUp(string Password, string Confirmation);

sealed class BookingValidator : Validator<Booking>
{
    public BookingValidator()
    {
        RuleFor(x => x.CheckOut).GreaterThan(x => x.CheckIn);
        RuleFor(x => x.Guests).InclusiveBetween(x => x.MinGuests, x => x.MaxGuests);
    }
}

sealed class SignUpValidator : Validator<SignUp>
{
    public SignUpValidator() => RuleFor(x => x.Confirmation).Equal(x => x.Password);
}
```

The other member follows the rules of a selector, and its display name goes into the message:
`'Check Out' must be greater than 'Check In'.` Under `RuleForEach`, each item is compared with a member of the parent.
A comparison ignores an other member that is `null`, so a between rule then checks only its other bound; `Equal` fails
against `null`, and `NotEqual` passes. Reversed bounds fail the value instead of throwing, since they are known only per
object.

A value-type member can be compared with a nullable one of the same type either way, such as a `DateOnly` with a
`DateOnly?`, or a `DateOnly?` with a `DateOnly`. On a member of type `object` or of a nullable value type,
`Equal(null)` binds the selector form and fails with FE1001; check for `null` with `Null()`. On a nullable value type,
`Equal(default)` compares with the default of the underlying type, `0` for an `int?`.

### Conditions

`When(condition)` returns the rules that the condition applies to. Every chain added through it is conditional, and
`RuleFor` after a rule continues in the same scope, so one condition can cover several chains:

```csharp
sealed record Company(bool IsBusiness, string Country, string? VatNumber, string? Registry);

sealed class CompanyValidator : Validator<Company>
{
    public CompanyValidator()
    {
        When(x => x.IsBusiness)
            .RuleFor(x => x.VatNumber).NotEmpty()
            .RuleFor(x => x.Registry)
                .NotEmpty()
                .MaxLength(20);

        When(x => x.Country == "PL", rules =>
        {
            rules.RuleFor(x => x.VatNumber).Matches(@"^PL\d{10}$");
        })
        .Otherwise(rules =>
        {
            rules.RuleFor(x => x.VatNumber).MaxLength(15);
        });
    }
}
```

The block form passes the conditional rules to a lambda, and only the block form has `Otherwise`, which declares the
rules for the case that the condition is `false`. Inside a block, rules go through the block's parameter; calling the
validator's own `RuleFor` there adds an unconditional rule, which is [FE1004](diagnostics.md#fe1004). A condition that
no rule follows is [FE1003](diagnostics.md#fe1003).

Conditions do not nest, and rule builders have no `When`: several conditions are one predicate
(`x.IsBusiness && x.IsEu`), a condition on some items of a collection is [`Where`](#collections), and a condition on a
nested object goes on the outer chain or into the nested validator. There is no `Unless`; negate the condition. A
condition runs once for every chain it applies to, so it should be cheap and have no side effects.

`WhenAsync` is `When` with an asynchronous condition. It can take up to three services after the object, named by the
lambda's parameter types and resolved like the [services of a rule](#services-in-rules):

```csharp
sealed record Address(string Country, string City, string Zip);

interface IFeatureFlags
{
    ValueTask<bool> IsEnabledAsync(string name, CancellationToken cancellationToken);
}

sealed class StrictAddressValidator : Validator<Address>
{
    public StrictAddressValidator()
    {
        WhenAsync((Address address, IFeatureFlags flags, CancellationToken ct)
                => flags.IsEnabledAsync("strict-zip", ct))
            .RuleFor(x => x.Zip).Matches(@"^\d{5}$");
    }
}
```

It also runs once for every chain it applies to, so an expensive condition caches its own answer. It has no block form.

`WhenValid()` applies to the rules after it only while the run has recorded no failure, so a costly rule, such as a
database lookup, does not run on input that is already invalid. Failures of nested validators and of earlier
`WhenValid` rules count; a validator nested with `SetValidator` or `Include` counts from its own start. It is checked
once per chain, so a failure inside a `WhenValid` chain does not stop the next rule of that chain;
`StopOnFirstFailure()` does. It has a block form, `WhenValid(rules => ...)`:

```csharp
sealed record Transfer(string From, string To, decimal Amount);

interface IAccounts
{
    ValueTask<bool> ExistsAsync(string account, CancellationToken cancellationToken);
}

sealed class TransferValidator : Validator<Transfer>
{
    public TransferValidator()
    {
        RuleFor(x => x.From).NotEmpty();
        RuleFor(x => x.To).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0);

        WhenValid()
            .RuleFor(x => x.To)
            .MustAsync((string account, IAccounts accounts, CancellationToken ct) => accounts.ExistsAsync(account, ct))
            .WithMessage("The account does not exist.");
    }
}
```

### Nested objects

A nested object gets its own validator. `SetValidator(instance)` runs one instance, and `SetValidator<TValidator>()`
runs one shared instance per validator type, created on first use, which needs a parameterless constructor.
`ChildRules` declares the nested rules in place. Failures get the member's path as a prefix, `Shipping.City`:

```csharp
sealed record Shipment(Address? Shipping, Address? Billing);

sealed class AddressValidator : Validator<Address>
{
    public AddressValidator()
    {
        RuleFor(x => x.City).NotEmpty();
        When(x => x.Country == "PL").Include<PolishAddressRules>();
    }
}

sealed partial class PolishAddressRules : Validator<Address>
{
    public PolishAddressRules() => RuleFor(x => x.Zip).Matches(Zip());

    [GeneratedRegex(@"^\d{2}-\d{3}$")]
    private static partial Regex Zip();
}

sealed class ShipmentValidator : Validator<Shipment>
{
    public ShipmentValidator()
    {
        RuleFor(x => x.Shipping)
            .NotNull()
            .SetValidator<AddressValidator>();
        RuleFor(x => x.Billing).ChildRules(billing => billing.RuleFor(x => x.Country).NotEmpty());
    }
}
```

A `null` nested object skips its rules, so `NotNull()` makes it required. `Include(instance)` and
`Include<TValidator>()` run the rules of another validator of the same type at the same path; inside `When`, only when
the condition holds. Nesting is always explicit: no validator is looked up by the type of a member.

On a `Nullable<T>` member, such as a `Point?`, `SetValidator(instance)`, `SetValidator<TValidator>()` and `ChildRules`
take a validator or rules for `T`, and a `null` is skipped. A validator for `Point?` itself goes on a chain that keeps
the nullable type, `RuleFor<Point?>(x => x.Origin).SetValidator(new NullablePointValidator())`, or
`RuleForEach<Point?>(x => x.Corners)` for items.

A member whose declared type is a base type is validated by the runtime type of its value with
`SetDerivedValidator<TDerived, TValidator>()` or `SetDerivedValidator(instance)`. The validator runs at the member's
path only when the value is a `TDerived`; any other value passes, and several calls cover several derived types:

```csharp
abstract record Shape;

sealed record Circle(double Radius) : Shape;

sealed record Square(double Side) : Shape;

sealed record Drawing(Shape Shape);

sealed class CircleValidator : Validator<Circle>
{
    public CircleValidator() => RuleFor(x => x.Radius).GreaterThan(0);
}

sealed class SquareValidator : Validator<Square>
{
    public SquareValidator() => RuleFor(x => x.Side).GreaterThan(0);
}

sealed class DrawingValidator : Validator<Drawing>
{
    public DrawingValidator()
        => RuleFor(x => x.Shape)
            .NotNull()
            .SetDerivedValidator<Circle, CircleValidator>()
            .SetDerivedValidator(new SquareValidator());
}
```

The generic form checks that `TDerived` derives from the member's type when the rule is declared and throws
`InvalidOperationException`. The instance form checks it at compile time, against the builder's type: through a
builder viewed as `IRuleBuilder<T, Shape>` over a `Circle` member, a `SquareValidator` compiles and throws the same way
when the rule is declared.

Recursive data works: `RuleForEach(x => x.Children).SetValidator<NodeValidator>()` follows a tree. A nested validator
skips an object that is already being validated higher on the same path, so a cyclic graph ends, and validates an
object reached on two branches on both. Recursion deeper than the stack allows throws
`InsufficientExecutionStackException` instead of ending the process. This stack guard does not bound recursion whose
rules await on every level, since each level resumes on a fresh stack. In an endpoint, the depth and the number of
objects one parameter's validation visits are bounded as well (see [Limits](requests-and-responses.md#limits)).

`Include` and a validator nested at `x => x` stay on the same object, so neither the cycle check nor those limits count
them. On one object, validators run at most 32 deep this way: entering one more throws `InvalidOperationException`,
whose message names the runtime type of the validator instance being entered. So a validator that is included in itself
or nested in itself at `x => x`, directly or through other validators, ends after 32 levels, in an endpoint or outside
one, whether or not its rules await; in an endpoint, a call that reaches its error cap first ends there. The count
starts again at every member and collection item, so a recursive validator may include other validators on every level.
`Describe()` of a validator that includes itself outside `When` and `WhenAsync` throws
`InsufficientExecutionStackException`.

The limits, the cycle check and this count cover `Validator<T>` classes. An `IValidator<T>` of your own that is nested
with `SetValidator`, `SetDerivedValidator` or `Include` runs as a call of its own: all its rules run, only its failures
past the cap are dropped, and none of the three reaches into it, so only the stack guard stops a loop that passes
through it, and nothing does once its rules await.

### Collections

`RuleForEach` applies its rules to every item, at the path `Lines[i]`. Rules on the collection itself, such as
`NotEmpty` or `MaxLength`, go on a `RuleFor` chain. `Where` keeps only the items its predicate accepts, and failures
keep the item's original index:

```csharp
sealed record CartLine(string Sku, int Quantity, bool IsDigital, string? Url);

sealed record Cart(List<CartLine> Lines);

sealed class CartValidator : Validator<Cart>
{
    public CartValidator()
    {
        RuleFor(x => x.Lines)
            .NotEmpty()
            .MaxLength(50);
        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(x => x.Sku).NotEmpty();
            line.RuleFor(x => x.Quantity).InclusiveBetween(1, 100);
        });
        RuleForEach(x => x.Lines)
            .Where(line => line.IsDigital)
            .ChildRules(line => line.RuleFor(x => x.Url).NotEmpty());
    }
}
```

A `null` collection skips its item rules. A `null` item reaches only `NotNull` and `NotEmpty`, so
`RuleForEach(x => x.Tags).NotNull()` reports `Tags[2]` for a `null` third item, and the `Where` predicate never sees it.
Items of a nullable value type are narrowed like members: over a `List<int?>`, the rules and the `Where` predicate take
an `int`, and `NotNull()` may still follow `Where`.

### Chain options

By default every rule of a chain runs and every failure is reported. `StopOnFirstFailure()` stops the chain after the
first rule that fails; a nested validator is a step of the chain too. Chains are independent, even on the same member.

`WithName` changes the display name for the whole chain, with a text or with a function of the object:

```csharp
sealed record Payment(decimal Amount, string Currency, string Card);

sealed class PaymentValidator : Validator<Payment>
{
    public PaymentValidator()
    {
        RuleFor(x => x.Amount)
            .GreaterThan(0)
            .WithName(x => $"Amount in {x.Currency}");
        RuleFor(x => x.Card)
            .StopOnFirstFailure()
            .NotEmpty()
            .Length(16, 16)
            .WithName("Card number")
            .WithMessage("'{PropertyName}' must have 16 digits.")
            .WithErrorCode("CardLength");
    }
}
```

`WithMessage` and `WithErrorCode` apply to the rule before them, here `Length`. A message's `{PropertyName}` becomes the
display name: the selector's member split into words (`CheckOut` gives `Check Out`), the type name for `x => x`, or the
`WithName`. A placeholder key of the rule's default message becomes its value, as in
`.GreaterThan(5).WithMessage("'{PropertyName}' must exceed {limit}.")`, and `{limit:N1}` formats it in the invariant
culture; the keys of the built-in rules are listed under [Messages and translations](#messages-and-translations).
`{{PropertyName}}` and `{{limit}}` write the placeholder as text, and every other brace stays in the message as written:
a FluentValidation-style `{ComparisonValue}` or `{PropertyValue}`, a `{0}`, a JSON sample. A message that shows the
value is built with `WithMessage((x, value) => ...)`, from the object and the value, and is reported as returned: a
`{PropertyName}` in it stays as written. A presence rule that fails on `null` has no value, so it skips that factory and
reports its text `WithMessage`; without one, it falls back to the provider's text and then the default, as described in
[Messages and translations](#messages-and-translations). The default message of `Must` is
`'{PropertyName}' is invalid.`

### Custom rules

A rule of your own is an extension member on `IRuleBuilder<T, TProperty>`, built on `Must`, so it reads like a
built-in one:

```csharp
static class ShopRules
{
    extension<T>(IRuleBuilder<T, string> rule)
    {
        public IRuleOptions<T, string> Sku()
            => rule.Must(static value => value.Length == 8 && value.All(char.IsAsciiLetterOrDigit))
                .WithDefaultMessage("'{PropertyName}' must be an 8-character SKU.")
                .WithErrorCode("Sku")
                .WithMetadata(new PatternMetadata("^[A-Za-z0-9]{8}$"));
    }

    extension<T>(IRuleBuilder<T, int> rule)
    {
        public IRuleOptions<T, int> MultipleOf(int factor)
            => rule.Must(value => value % factor == 0)
                .WithDefaultMessage(ctx => $"'{ctx.PropertyName}' must be a multiple of {factor}.")
                .WithErrorCode("MultipleOf");
    }
}
```

`WithDefaultMessage` sets a default that the user's `WithMessage` replaces, whether it comes before or after.
The second form takes a function that returns an interpolated string: `ctx.PropertyName` is the display name, and every
other placeholder is a value whose key is its expression, here `factor`. A translation or a `WithMessage` text shows that
value as `{factor}`, so a computed value gets a local with a telling name rather than a `{factor * 2}`. The function
runs on the first failure that needs the default text or one of its values, so declaring a rule builds no text, and
later failures reuse that text; the values it captures should not change after the rule is declared. Each value is
written in the invariant culture, with dates and times in ISO 8601 as System.Text.Json writes them. An interpolated
string passed without the lambda, `WithDefaultMessage($"... {factor}.")`, is formatted by C# when the rule is declared,
in the current culture of that moment (`1234,5` under `de-DE`, where the lambda writes `1234.5`), and its values have no
keys, so a translation cannot show them.

A rule for a value type serves its nullable form too: `RuleFor` narrows an `int?` member to `int`, so `MultipleOf`
applies to both and is skipped for `null`. A rule written for `IRuleBuilder<T, int?>` applies only to a chain that
keeps the nullable type, `RuleFor<int?>(...)` or `RuleForEach<int?>(...)`.

A check that reports several failures, or failures at other paths, is a `Custom` rule. Paths are relative to the
chain's member, and `x => x` puts the rule at the object level:

```csharp
sealed record Schedule(DateOnly Start, DateOnly End, List<DateOnly> Holidays);

sealed class ScheduleValidator : Validator<Schedule>
{
    public ScheduleValidator()
        => RuleFor(x => x).Custom((schedule, context) =>
        {
            for (var i = 0; i < schedule.Holidays.Count; i++)
            {
                if (schedule.Holidays[i] < schedule.Start || schedule.Holidays[i] > schedule.End)
                {
                    context.AddFailure("The holiday is outside the schedule.", "Outside", $"Holidays[{i}]");
                }
            }
        });
}
```

`Must((value, context) => ...)` and `Custom` receive a `RuleContext<T>` with the object (`Instance`), the
`PropertyPath` and the `DisplayName`. `AddFailure` reports its message as given, so a message that shows the name takes
it from `context.DisplayName`: `context.AddFailure($"'{context.DisplayName}' is odd.")`. Its `path` is written in
member names, not JSON names, and on an endpoint it is translated like any other path (see
[Value errors](requests-and-responses.md#value-errors)).

### Services in rules

A rule asks for services as typed parameters after the value, up to three, as minimal API handlers do. `Must` and
`MustAsync` infer the service types from the lambda, so the value's type is written too:

```csharp
sealed record Registration(string Email, string Name);

interface IUsers
{
    bool IsBlocked(string email);

    ValueTask<bool> IsEmailFreeAsync(string email, CancellationToken cancellationToken);
}

sealed class RegistrationValidator : Validator<Registration>
{
    public RegistrationValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress()
            .Must((string email, IUsers users) => !users.IsBlocked(email))
            .WithErrorCode("Blocked")
            .MustAsync((string email, IUsers users, CancellationToken ct) => users.IsEmailFreeAsync(email, ct))
            .WithMessage("The email is already registered.")
            .WithErrorCode("Taken");
    }
}
```

The services resolve when the rule runs, from the services the validator runs with: the request's in an endpoint (see
[the next part](#validators-and-dependency-injection) for the others). A rule skipped by a condition or a `null` value
resolves nothing, and a synchronous check against a service stays synchronous. Inside `Custom`, or for a keyed service,
`context.GetRequiredService<TService>()` and `context.GetRequiredKeyedService<TService>(key)` do the same. A validator
called without services runs every rule that needs none; a rule that asks for a service then throws
`InvalidOperationException`.

`MustAsync`, `CustomAsync` and `WhenAsync` take delegates that return `ValueTask` and receive the call's cancellation
token, which is `HttpContext.RequestAborted` in an endpoint. After a rule or condition awaits, the token is checked
before each further chain and item, and a cancelled call throws `OperationCanceledException`. Exceptions from
selectors, conditions and rules are not caught.

### Messages and translations

A failure reports, in this order: the rule's `WithMessage` (for a presence rule that fails on `null`, only a text one,
since a factory needs the value); otherwise, when the rule has an error code, the text of the registered
`IValidationMessageProvider` for that code; otherwise the rule's default message. The provider turns an error code into
a message, for example a translation:

```csharp
sealed class GermanMessages : IValidationMessageProvider
{
    public string? GetMessage(string errorCode) => errorCode switch
    {
        "NotEmpty" => "'{PropertyName}' darf nicht leer sein.",
        "InclusiveBetween" => "'{PropertyName}' muss zwischen {from} und {to} liegen.",
        _ => null,
    };
}
```

```csharp
builder.Services.AddSingleton<IValidationMessageProvider, GermanMessages>();
```

Its text is read like a `WithMessage` text: `{PropertyName}` is the display name, and `{from}` and `{to}` are placeholder
keys of the rule's default message, the bounds here. `null` keeps the default. A text given to `WithDefaultMessage`
replaces only the default's text, so the provider still gets the rule's values. They are written as in the default, in
the invariant culture, and `{from:N1}` applies a format specifier in it; the provider picks the language itself,
typically from `CultureInfo.CurrentUICulture`, which ASP.NET Core's request localization sets. It translates messages,
not display names. A key the rule does not have, a format specifier the value rejects (`{from:Q}`), a standard format
with a precision above 99 (`{from:N100}`), a `{0}` and every other brace stay in the message as written, so a typo in a
translation shows in the message instead of failing the request, and no precision makes a message huge.

The provider is resolved from the services the rule runs with each time a rule with an error code fails and no
`WithMessage` applies, so a valid request never resolves it, and a validator without services never asks it. A
presence rule whose only `WithMessage` is a factory asks it when it fails on `null`. A rule without an error
code, such as a plain `Must`, never asks it either; give it one with `WithErrorCode` and the provider can translate it.
`AddFailure` messages are not looked up.

`MinLength`, `MaxLength` and `Length` have one code each for strings and collections, although the defaults say
"characters" or "items". A rule whose translation should differ takes its own code,
`.MinLength(1).WithErrorCode("MinItems")`, and the provider translates that.

Each built-in rule's code is its name, and its default message is the template below with the values filled in. A
provider that returns the template unchanged reproduces the default, and a translation shows a value by its key, in any
order:

| Code | Default template | Keys |
|---|---|---|
| `NotNull` | `'{PropertyName}' is required.` | none |
| `NotEmpty` | `'{PropertyName}' must not be empty.` | none |
| `Null` | `'{PropertyName}' must be empty.` | none |
| `Empty` | `'{PropertyName}' must be empty.` | none |
| `MinLength`, string | `'{PropertyName}' must be at least {min} characters long.` | `min` |
| `MaxLength`, string | `'{PropertyName}' must be at most {max} characters long.` | `max` |
| `Length`, string | `'{PropertyName}' must be between {min} and {max} characters long.` | `min`, `max` |
| `MinLength`, collection | `'{PropertyName}' must contain at least {min} items.` | `min` |
| `MaxLength`, collection | `'{PropertyName}' must contain at most {max} items.` | `max` |
| `Length`, collection | `'{PropertyName}' must contain between {min} and {max} items.` | `min`, `max` |
| `Matches` | `'{PropertyName}' is not in the correct format.` | none |
| `EmailAddress` | `'{PropertyName}' is not a valid email address.` | none |
| `PrecisionScale` | `'{PropertyName}' must have at most {precision} digits, with allowance for {scale} decimals.` | `precision`, `scale` |
| `GreaterThan` | `'{PropertyName}' must be greater than {limit}.` | `limit` |
| `GreaterThanOrEqualTo` | `'{PropertyName}' must be greater than or equal to {limit}.` | `limit` |
| `LessThan` | `'{PropertyName}' must be less than {limit}.` | `limit` |
| `LessThanOrEqualTo` | `'{PropertyName}' must be less than or equal to {limit}.` | `limit` |
| `InclusiveBetween` | `'{PropertyName}' must be between {from} and {to}.` | `from`, `to` |
| `ExclusiveBetween` | `'{PropertyName}' must be between {from} and {to} (exclusive).` | `from`, `to` |
| `GreaterThan`, member | `'{PropertyName}' must be greater than '{limit}'.` | `limit` (the member's name) |
| `GreaterThanOrEqualTo`, member | `'{PropertyName}' must be greater than or equal to '{limit}'.` | `limit` (the member's name) |
| `LessThan`, member | `'{PropertyName}' must be less than '{limit}'.` | `limit` (the member's name) |
| `LessThanOrEqualTo`, member | `'{PropertyName}' must be less than or equal to '{limit}'.` | `limit` (the member's name) |
| `InclusiveBetween`, member | `'{PropertyName}' must be between '{from}' and '{to}'.` | `from`, `to` (the members' names) |
| `ExclusiveBetween`, member | `'{PropertyName}' must be between '{from}' and '{to}' (exclusive).` | `from`, `to` (the members' names) |
| `Equal` | `'{PropertyName}' must be equal to '{value}'.` | `value` |
| `Equal`, member | `'{PropertyName}' must be equal to '{value}'.` | `value` (the member's name) |
| `NotEqual` | `'{PropertyName}' must not be equal to '{value}'.` | `value` |
| `NotEqual`, member | `'{PropertyName}' must not be equal to '{value}'.` | `value` (the member's name) |
| `IsInEnum` | `'{PropertyName}' must be a defined {enumName} value.` | `enumName` (the enum's type name) |
| `IsEnumName` | `'{PropertyName}' must be a defined {enumName} name.` | `enumName` (the enum's type name) |

A "collection" row covers `IEnumerable<T>` and `ImmutableArray<T>`. A "member" row is the form with selectors, such as
`GreaterThan(x => x.Start)`: it shares its code and its keys with the rule of the same name, and its values are display
names, such as `Min Guests`, where the other form has values, so one translation serves both. `Must`, `MustAsync` and
their service forms have no code until `WithErrorCode` gives one, and no keys.

### Describing the rules

`Describe()` lists the metadata of the rules that hold for every input the validator accepts: the unconditional ones
and the `WhenValid` ones, with the rules of an unconditional `Include`. Rules after `When` or `WhenAsync`, in an
`Otherwise`, behind `Where` and in nested validators are left out, and item rules are marked `IsCollectionItem`.
`NotNull` describes `RequiredMetadata`. `NotEmpty` describes `RequiredMetadata` too, and on a string, a collection or
an `ImmutableArray<T>` also `LengthMetadata` with a minimum of 1; on a value type that is not nullable it describes
nothing. The length rules describe `LengthMetadata`, the comparisons with values `RangeMetadata`, `Matches` a
`PatternMetadata` and `EmailAddress` `FormatMetadata("email")`:

```csharp
static class CustomerRules
{
    public static void Print()
    {
        foreach (var description in new CustomerValidator().Describe())
        {
            Console.WriteLine($"{description.Path}: {description.Metadata}");
        }
    }
}
```

```text
Name: RequiredMetadata { }
Name: LengthMetadata { Minimum = 1, Maximum =  }
Name: LengthMetadata { Minimum = , Maximum = 100 }
Email: FormatMetadata { Format = email }
Age: RangeMetadata { Minimum = 18, Maximum = 130, ExclusiveMinimum = False, ExclusiveMaximum = False }
```

The first two lines come from `NotEmpty`, the third from `MaxLength(100)`. A record prints a `null` member as nothing,
so the empty `Maximum` and `Minimum` are bounds that are not set.

FluentEndpoints does not put this description into the OpenAPI document (see [What the document does not
say](openapi.md#what-the-document-does-not-say)).

### Inline validators and tests

`InlineValidator<T>` takes its rules from a delegate, so a small validator or a test needs no class. The delegate gets
the rules of a `ChildRules` block, without `When`:

```csharp
static class InlineExample
{
    public static readonly InlineValidator<Customer> Validator = new(rules =>
    {
        rules.RuleFor(x => x.Name).NotEmpty();
        rules.RuleFor(x => x.Age).GreaterThanOrEqualTo(18);
    });
}
```

`FluentEndpoints.Validation.Testing` holds two assertions on a `ValidationResult`. `ShouldHaveError(path, errorCode)`
passes when an error has that path, and that code when one is given; `ShouldNotHaveErrorFor(path)` passes when none
has. Otherwise they throw `ValidationAssertionException`, which every test framework reports as a failure, with the
errors the result has:

```csharp
using FluentEndpoints.Validation.Testing;
using Shop.Endpoints;
using Xunit;

namespace Shop.Tests;

public class CustomerValidatorTests
{
    [Fact]
    public async Task Rejects_An_Empty_Name()
    {
        var customer = new Customer("", null, 30);

        var result = await new CustomerValidator().ValidateAsync(customer, TestContext.Current.CancellationToken);

        result.ShouldHaveError("Name", "NotEmpty");
        result.ShouldNotHaveErrorFor("Age");
    }
}
```

## Validators and dependency injection

A validator is a singleton, as ASP.NET Core middleware is: it is built once and shared by every request. Singleton
dependencies, such as `IOptions<T>`, `TimeProvider` or another validator, go through its constructor. Per-request
services, such as a `DbContext` or a repository, go through [rule parameters](#services-in-rules), which resolve them
from the request's services each time the rule runs:

```csharp
sealed record Order(string Name, int Quantity, Address Shipping);

sealed class OrderLimits
{
    public int MaxQuantity { get; set; } = 1000;
}

interface IOrders
{
    ValueTask<bool> IsNameFreeAsync(string name, CancellationToken cancellationToken);
}

sealed class OrderValidator : Validator<Order>
{
    public OrderValidator(IOptions<OrderLimits> limits, AddressValidator address)
    {
        RuleFor(x => x.Quantity).InclusiveBetween(1, limits.Value.MaxQuantity);
        RuleFor(x => x.Shipping).SetValidator(address);
        RuleFor(x => x.Name)
            .MustAsync((string name, IOrders orders, CancellationToken ct) => orders.IsNameFreeAsync(name, ct))
            .WithMessage("An order with this name already exists.");
    }
}
```

A nested validator with dependencies is taken as its class, or as `Validator<T>`, and nested by instance. Do not take
`IValidator<T>`: dependency injection registers it as scoped, and a validator that takes it in a public constructor is
[FE1005](diagnostics.md#fe1005).

Do not take any other scoped service in the constructor either. Outside Development, the singleton keeps the first
instance it receives for the life of the application, and every request shares it. In Development, where ASP.NET Core
validates scopes, `builder.Build()` throws instead. For a `CouponValidator` whose constructor takes a scoped `AppDb`,
the innermost exception reads:

```text
Cannot consume scoped service 'Shop.Endpoints.AppDb' from singleton 'Shop.Endpoints.CouponValidator'.
```

### Registering validators

In a project with endpoints, `AddFluentEndpoints()` registers the project's validators (see [Automatic
registration](#automatic-registration)). Anywhere else, and for a validator from another assembly,
`AddValidator<T, TValidator>()` registers one:

```csharp
builder.Services.AddValidator<Customer, CustomerValidator>();
```

It registers `TValidator` as a singleton built by the container, the same instance as `Validator<T>`, and
`IValidator<T>` as a scoped service: the validator bound to the scope it is resolved from, so its rules resolve their
services there. The last `AddValidator` for a type wins. The container builds the validator on first use, so a mistake
in its rules shows then.

`IValidator<T>` is what your own code takes to validate with services, for example a service that validates a message
before it handles it:

```csharp
sealed class Importer(IValidator<Order> validator)
{
    public async Task<bool> ImportAsync(Order order, CancellationToken cancellationToken)
    {
        var result = await validator.ValidateAsync(order, cancellationToken);
        return result.IsValid;
    }
}
```

`WithServices(provider)` binds a validator to a service provider yourself; the validator does not change, and the
result is an `IValidator<T>`. A bound validator nested with `SetValidator` or `Include` runs with the services of the
call that nests it, or with its own when that call has none.

### Without endpoints

The library needs neither ASP.NET Core nor dependency injection: `new CustomerValidator().ValidateAsync(customer)` runs
every rule that needs no service. With `Microsoft.Extensions.DependencyInjection`, register validators with
`AddValidator` and resolve `IValidator<T>` from a scope:

```csharp
static class RegistrationCheck
{
    public static async Task RunAsync(IUsers users)
    {
        await using var services = new ServiceCollection()
            .AddSingleton(users)
            .AddValidator<Registration, RegistrationValidator>()
            .BuildServiceProvider();
        await using var scope = services.CreateAsyncScope();

        var validator = scope.ServiceProvider.GetRequiredService<IValidator<Registration>>();
        var result = await validator.ValidateAsync(new Registration("ada@example.com", "Ada"));

        Console.WriteLine(result.IsValid);
    }
}
```

Outside an endpoint a call has none of an endpoint's [limits](requests-and-responses.md#limits): it collects failures
without a cap and walks every nested object.

## Validation in endpoints

In a project that references `FluentEndpoints.Validation`, the generated request delegate validates the parameters of
`Handle` after binding them, with the request's services and `RequestAborted`. When a rule fails it answers 400, and
the endpoint is not created:

```csharp
sealed record NewOrder(string Customer, string? Email, List<CartLine> Lines);

sealed class NewOrderValidator : Validator<NewOrder>
{
    public NewOrderValidator()
    {
        RuleFor(x => x.Customer).NotEmpty();
        RuleFor(x => x.Email).EmailAddress();
        RuleFor(x => x.Lines).NotEmpty();
        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(x => x.Sku).Sku();
            line.RuleFor(x => x.Quantity).InclusiveBetween(1, 100);
        });
    }
}

sealed class PlaceOrder : IEndpoint
{
    public static void Map(IEndpointBuilder builder) => builder.MapPost("/orders");

    public string Handle(NewOrder order) => order.Customer;
}
```

```csharp
builder.Services.AddFluentEndpoints();
```

A request with an empty customer, an invalid email and a bad line, against the application running on
`127.0.0.1:5218` in Development (the `Date` and `Server` headers are left out, and the body is indented here; `curl`
prints it on one line):

```text
$ curl -i --json '{"customer":"","email":"ada","lines":[{"sku":"abc","quantity":0}]}' http://127.0.0.1:5218/orders
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json
Transfer-Encoding: chunked

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "customer": ["'Customer' must not be empty."],
    "email": ["'Email' is not a valid email address."],
    "lines[0].sku": ["'Sku' must be an 8-character SKU."],
    "lines[0].quantity": ["'Quantity' must be between 1 and 100."]
  },
  "errorCodes": {
    "customer": ["NotEmpty"],
    "email": ["EmailAddress"],
    "lines[0].sku": ["Sku"],
    "lines[0].quantity": ["InclusiveBetween"]
  }
}
```

The keys are the client's names: the JSON names of a body, after the naming policy and `[JsonPropertyName]`, and the
request name of a route, query or header value, followed by the validator's path. The application's
`DictionaryKeyPolicy`, if it sets one, then converts each key (see
[How the body is written](requests-and-responses.md#how-the-body-is-written)). Each message keeps the validator's
text, and `errorCodes` lists each message's code (see [Error codes](requests-and-responses.md#error-codes)). The errors
of all validated parameters merge into one 400, which [Limits](requests-and-responses.md#limits) caps.

FluentEndpoints does not read `[JsonNamingPolicy]` on a type. System.Text.Json reads the body by the attribute's names,
and the key of a JSON error and the OpenAPI schema use them too, but a validator's key follows the serializer's
`PropertyNamingPolicy`, so one endpoint can answer with two spellings. With
`[JsonNamingPolicy(JsonKnownNamingPolicy.SnakeCaseLower)]` on `record Signup(string FirstName)`, the body
`{"first_name":""}` fails `NotEmpty` under `firstName`, and `{"first_name":5}` fails under `first_name`. On a validated
type, name the members with `[JsonPropertyName]`, which every key and the schema follow.

With the `GermanMessages` provider of [Messages and translations](#messages-and-translations) registered, the same
`/orders` request in Development answers with its texts for `NotEmpty` and `InclusiveBetween`, and keeps the defaults
of the codes it returns `null` for:

```text
$ curl -i --json '{"customer":"","email":"ada","lines":[{"sku":"abc","quantity":0}]}' http://127.0.0.1:5218/orders
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json
Transfer-Encoding: chunked

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "customer": ["'Customer' darf nicht leer sein."],
    "email": ["'Email' is not a valid email address."],
    "lines[0].sku": ["'Sku' must be an 8-character SKU."],
    "lines[0].quantity": ["'Quantity' muss zwischen 1 und 100 liegen."]
  },
  "errorCodes": {
    "customer": ["NotEmpty"],
    "email": ["EmailAddress"],
    "lines[0].sku": ["Sku"],
    "lines[0].quantity": ["InclusiveBetween"]
  }
}
```

Validation runs after binding and before filters, so a filter sees only valid values and does not run for a 400. See
[What a request meets, in order](filters-and-conventions.md#what-a-request-meets-in-order).

### Automatic registration

`AddFluentEndpoints()` registers every concrete, non-generic validator class of the project that dependency injection
can construct: one with a public constructor whose parameters are reference types other than `string`, or have
defaults. Each becomes a singleton. When exactly one such validator targets a type, it is also registered as that type's
`Validator<T>` and `IValidator<T>`, as `AddValidator` does, and endpoints use it.

A validator with other constructor parameters, such as a fragment that takes a value and is nested by instance, is not
registered. If the type an endpoint takes has no registrable validator but has such a fragment, the endpoint reports
[FE0011](diagnostics.md#fe0011), so such a fragment is never skipped silently.

A validator declared in another assembly is not seen. It is registered with `AddValidator<T, TValidator>()`, and
without that registration the project compiles without a diagnostic and the endpoint runs without validation. See
[Validators from other assemblies](projects-and-tests.md#validators-from-other-assemblies).

### Which parameters are validated

Every parameter bound from the request that has a validator is validated, files included. The special parameters
are not: `HttpContext`, `HttpRequest`, `HttpResponse`, `ClaimsPrincipal`, `CancellationToken`, `Stream` and
`PipeReader`. A parameter whose value is `null`, such as an optional query value that is absent, is not validated. A
`Nullable<T>` parameter is validated by the validator for `T`, or, when `T` has none, by one for `T?`.
[`AddValidation`](#choosing-a-validator) may choose a validator for either; a choice for `T` wins over one for `T?`.

An `[AsParameters]` group is validated as a whole by the validator of its own type. The validators of its members' types
do not run on their own, so a group validator nests them with `SetValidator`. A group without a validator, one of
whose members' types has a validator in the project, is [FE0015](diagnostics.md#fe0015).

### Choosing a validator

A type often has several validators: fragments for `Include`, targets of `SetValidator`, variants. An endpoint that
takes such a type must choose, or the build fails with [FE0009](diagnostics.md#fe0009), whose code fix offers each
choice. Two calls in `Map` decide:

```csharp
sealed class StrictCustomerValidator : Validator<Customer>
{
    public StrictCustomerValidator() => Include<CustomerValidator>();
}

sealed class CreateCustomer : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/customers")
            .AddValidation<StrictCustomerValidator>();

    public string Handle(Customer customer) => customer.Name;
}

sealed class ImportCustomer : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/customers/import")
            .DisableValidation();

    public string Handle(Customer customer) => customer.Name;
}
```

`AddValidation<TValidator>()` picks the validator for the parameters of its type, in place of the registered one.
`DisableValidation()`, ASP.NET Core's convention, turns validation off for the endpoint. A choice that names no
validator of a `Handle` parameter's type is [FE0010](diagnostics.md#fe0010). The generator looks for these calls in
`Map` only; [Validation conventions](filters-and-conventions.md#validation-conventions) covers them on a group.

Some mistakes show only when ASP.NET Core builds the endpoints, usually on the first request. Building then throws
`InvalidOperationException`, and no endpoint is routed:

- a choice that fits no parameter, for example one made on a group or, for a `Nullable<T>` parameter, one for `T?`
  next to one for `T`, or a second choice for a type already chosen;
- an `IValidator<T>` registered by hand instead of with `AddValidator`, as with
  `AddScoped<IValidator<Note>>(...)` for an endpoint that takes a `Note`:

  ```text
  'Note' has an IValidator<Note> registered directly; register it with AddValidator<Note, TValidator>() so endpoints
  can use it.
  ```

(The exception message is one line; it is wrapped here.)

An open-generic `IValidator<>` registration, such as `AddScoped(typeof(IValidator<>), ...)`, is never run by an
endpoint, and while the application has one, the check for an `IValidator<T>` registered by hand is off for every type.

### ASP.NET Core's validation alongside

ASP.NET Core has its own validation, `AddValidation()` from `Microsoft.Extensions.Validation`, for DataAnnotations.
It does not suit FluentEndpoints, and a call to it in a project with endpoints is [FE0016](diagnostics.md#fe0016):

- Microsoft's generator does not find a type that only a `Handle` takes unless the type is marked
  `[ValidatableType]`, so, unmarked, its DataAnnotations do not run.
- Attributes on the `Handle` parameters themselves, such as `[Range(1, 100)] int id`, are still checked, so an endpoint
  can end up validated by half. Their 400 carries no `errorCodes`; without `AddProblemDetails()` it is
  `application/json` with only `title`, `status` and `errors`, and with it `application/problem+json`.
- With `AddValidation()`, Microsoft's filter wraps every endpoint whose `Handle` takes a complex type or an attributed
  parameter, so those endpoints lose the fast path of an endpoint without filters.
- FluentEndpoints validates before filters run, so when both would reject a request, the client gets FluentEndpoints'
  400 alone.

Validate with `FluentEndpoints.Validation` and remove the call. When it serves minimal API endpoints of the same
project, suppress FE0016 at the call. `DisableValidation()` turns both off for an endpoint.
