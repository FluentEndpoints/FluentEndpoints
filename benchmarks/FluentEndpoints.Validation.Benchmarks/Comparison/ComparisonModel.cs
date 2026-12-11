using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Validation;
using DataAnnotationsResult = System.ComponentModel.DataAnnotations.ValidationResult;

namespace FluentEndpoints.Validation.Benchmarks.Comparison;

[ValidatableType]
public sealed class Order : IValidatableObject
{
    [Required]
    [MaxLength(100)]
    public required string Name { get; init; }

    [EmailAddress]
    public required string Email { get; init; }

    [Range(1, 1000)]
    public required int Quantity { get; init; }

    [Required]
    [MinLength(1)]
    [MaxLength(50)]
    public required List<Item> Items { get; init; }

    [Required]
    public required Address Shipping { get; init; }

    public required bool IsGift { get; init; }

    public required string? GiftMessage { get; init; }

    public IEnumerable<DataAnnotationsResult> Validate(ValidationContext validationContext)
    {
        if (IsGift && string.IsNullOrEmpty(GiftMessage))
        {
            yield return new DataAnnotationsResult("'Gift Message' must not be empty.", [nameof(GiftMessage)]);
        }
    }
}

public sealed class Item
{
    [Required]
    public required string ProductId { get; init; }

    [Range(0d, double.MaxValue, MinimumIsExclusive = true)]
    public required decimal Price { get; init; }
}

public sealed class Address
{
    [Required]
    public required string City { get; init; }

    [Length(6, 6)]
    public required string Zip { get; init; }
}
