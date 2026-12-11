using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Running;
using BenchmarkDotNet.Toolchains.InProcess.Emit;
using FluentEndpoints.Benchmarks;
using FluentEndpoints.Validation;
using FluentEndpoints.Validation.Benchmarks;

if (args is ["measure", .. var options])
{
    var benchmarks = new ValidatorBenchmarks();
    (string Name, bool Valid, Func<ValueTask<ValidationResult>> Validate)[] cases =
    [
        (nameof(ValidatorBenchmarks.Valid), true, benchmarks.Valid),
        (nameof(ValidatorBenchmarks.Invalid), false, benchmarks.Invalid),
        (nameof(ValidatorBenchmarks.InvalidWithProvider), false, benchmarks.InvalidWithProvider),
        (nameof(ValidatorBenchmarks.InvalidComputedName), false, benchmarks.InvalidComputedName),
        (nameof(ValidatorBenchmarks.ValidWithServices), true, benchmarks.ValidWithServices),
        (nameof(ValidatorBenchmarks.ValidWithAwaitingRule), true, benchmarks.ValidWithAwaitingRule),
        (nameof(ValidatorBenchmarks.ValidStruct), true, benchmarks.ValidStruct),
        (nameof(ValidatorBenchmarks.ValidNested), true, benchmarks.ValidNested),
        (nameof(ValidatorBenchmarks.ValidNullable), true, benchmarks.ValidNullable),
        (nameof(ValidatorBenchmarks.InvalidNullable), false, benchmarks.InvalidNullable),
        (nameof(ValidatorBenchmarks.ValidIncluded), true, benchmarks.ValidIncluded),
    ];

    foreach (var (name, valid, validate) in cases)
    {
        if ((await validate()).IsValid != valid)
        {
            throw new InvalidOperationException($"{name} validated to the wrong result.");
        }
    }

    await Sampler.MeasureAsync(
        [.. cases.Select(entry => new Scenario(entry.Name, async () => await entry.Validate()))],
        options,
        Console.Out);

    return 0;
}

BenchmarkSwitcher
    .FromAssembly(typeof(Program).Assembly)
    .Run(
        args,
        DefaultConfig.Instance.AddJob(Job.Default.WithToolchain(InProcessEmitToolchain.Instance).AsMutator()));

return 0;
