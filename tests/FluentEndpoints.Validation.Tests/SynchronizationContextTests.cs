using FluentEndpoints.Validation.Tests.Helpers;
using Shouldly;

namespace FluentEndpoints.Validation.Tests;

public class SynchronizationContextTests
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Async_Validation_Does_Not_Capture_The_Synchronization_Context()
    {
        var validator = new TestValidator<Order>(v =>
        {
            v.RuleFor(x => x.Name).MustAsync(DelayedTrueAsync);
            v.RuleForEach(x => x.Tags).MustAsync(DelayedTrueAsync);
            v.RuleFor(x => x.Shipping).SetValidator(new DelayedValidator());
            v.RuleFor(x => x.Shipping).ChildRules(shipping => shipping.Include(new DelayedValidator()));
        });
        var order = new Order("Bob", ["a", "b"], new Address("Paris"));
        var context = new CountingSynchronizationContext();
        var previous = SynchronizationContext.Current;

        Task<ValidationResult> pending;
        SynchronizationContext.SetSynchronizationContext(context);
        try
        {
            pending = validator.ValidateAsync(order, CancellationToken).AsTask();
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previous);
        }

        var result = await pending;

        result.IsValid.ShouldBeTrue();
        context.Posts.ShouldBe(0);
    }

    private static async ValueTask<bool> DelayedTrueAsync(string value, CancellationToken cancellationToken)
    {
        await Task.Delay(1, cancellationToken).ConfigureAwait(false);
        return true;
    }

    private sealed record Address(string City);

    private sealed record Order(string Name, List<string> Tags, Address Shipping);

    private sealed class DelayedValidator : IValidator<Address>
    {
        public async ValueTask<ValidationResult> ValidateAsync(
            Address instance,
            CancellationToken cancellationToken = default)
        {
            await Task.Delay(1, cancellationToken).ConfigureAwait(false);
            return ValidationResult.Success;
        }
    }

    private sealed class CountingSynchronizationContext : SynchronizationContext
    {
        private int _posts;

        public int Posts => _posts;

        public override void Post(SendOrPostCallback d, object? state)
        {
            Interlocked.Increment(ref _posts);
            base.Post(d, state);
        }
    }
}
