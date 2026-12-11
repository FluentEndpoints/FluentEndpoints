using System.Diagnostics;
using System.Globalization;
using System.Runtime;
using System.Text.RegularExpressions;

namespace FluentEndpoints.Benchmarks;

internal sealed record Scenario(string Name, Func<ValueTask> Operation);

internal static class Sampler
{
    public static async Task MeasureAsync(IReadOnlyList<Scenario> scenarios, string[] args, TextWriter output)
    {
        var selected = scenarios.Where(scenario => Selects(args, scenario.Name)).ToArray();
        var batches = Number(args, "--batches", 15);
        var batchTicks = Number(args, "--batch-ms", 50) * Stopwatch.Frequency / 1000;
        var warmupTicks = Number(args, "--warmup-ms", 2000) * Stopwatch.Frequency / 1000;
        var sizes = selected.Select(_ => 1L).ToArray();
        var operations = new long[selected.Length];
        var ticks = new long[selected.Length];

        for (var pass = 0; pass < 2; pass++)
        {
            Array.Clear(operations);
            Array.Clear(ticks);
            var end = Stopwatch.GetTimestamp() + warmupTicks * selected.Length;

            while (Stopwatch.GetTimestamp() < end)
            {
                for (var i = 0; i < selected.Length; i++)
                {
                    var sample = await RunAsync(selected[i].Operation, sizes[i]);
                    operations[i] += sizes[i];
                    ticks[i] += sample.Ticks;
                    sizes[i] = Math.Clamp(sizes[i] * batchTicks / Math.Max(1, sample.Ticks), 1, 2 * sizes[i]);
                }
            }
        }

        for (var i = 0; i < selected.Length; i++)
        {
            sizes[i] = Math.Max(1, operations[i] * batchTicks / Math.Max(1, ticks[i]));
        }

        var samples = selected.Select(_ => new Sample[batches]).ToArray();

        for (var batch = 0; batch < batches; batch++)
        {
            for (var i = 0; i < selected.Length; i++)
            {
                samples[i][batch] = await RunAsync(selected[i].Operation, sizes[i]);
            }
        }

        for (var i = 0; i < selected.Length; i++)
        {
            var size = sizes[i];

            WriteRow(
                output,
                selected[i].Name,
                Median(samples[i].Select(sample => sample.Ticks * 1e9 / Stopwatch.Frequency / size)),
                Median(samples[i].Select(sample => (double)sample.Bytes / size)),
                samples[i].Max(sample => sample.JittedIlBytes));
        }
    }

    public static void WriteRow(TextWriter output, string name, double nanoseconds, double bytes, long jittedIlBytes)
        => output.WriteLine(
            string.Create(CultureInfo.InvariantCulture, $"{name}\t{nanoseconds:F1}\t{bytes:F1}\t{jittedIlBytes}"));

    public static bool Selects(string[] args, string name)
        => Option(args, "--filter") is not { } filter || Regex.IsMatch(name, filter);

    public static string? Option(string[] args, string name)
    {
        var index = Array.IndexOf(args, name);

        return index < 0
            ? null
            : index + 1 < args.Length
                ? args[index + 1]
                : throw new ArgumentException($"{name} needs a value.", nameof(args));
    }

    private static long Number(string[] args, string name, long fallback)
    {
        var value = Option(args, name) is { } text ? long.Parse(text, CultureInfo.InvariantCulture) : fallback;
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value, name);

        return value;
    }

    private static async ValueTask<Sample> RunAsync(Func<ValueTask> operation, long count)
    {
        var jitted = JitInfo.GetCompiledILBytes(currentThread: false);
        var allocated = GC.GetTotalAllocatedBytes(precise: true);
        var start = Stopwatch.GetTimestamp();

        for (var i = 0L; i < count; i++)
        {
            await operation();
        }

        return new(
            Stopwatch.GetTimestamp() - start,
            GC.GetTotalAllocatedBytes(precise: true) - allocated,
            JitInfo.GetCompiledILBytes(currentThread: false) - jitted);
    }

    private static double Median(IEnumerable<double> values)
    {
        var sorted = values.Order().ToArray();
        var middle = sorted.Length / 2;

        return sorted.Length % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2;
    }

    private readonly record struct Sample(long Ticks, long Bytes, long JittedIlBytes);
}
