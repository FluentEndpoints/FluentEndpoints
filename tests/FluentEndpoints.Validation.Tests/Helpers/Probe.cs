using Shouldly;

namespace FluentEndpoints.Validation.Tests.Helpers;

internal sealed class Probe(bool passes)
{
    public int Runs { get; private set; }

    public async ValueTask<bool> RunAsync()
    {
        if (++Runs > 1000)
        {
            throw new ShouldAssertException("The awaiting rule ran more than 1000 times.");
        }

        await Task.Yield();
        return passes;
    }
}
