using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;

string[] measureArguments = [.. args.SkipWhile(arg => arg != "--").Skip(1)];
string? mode = null;
var baseline = "HEAD";
var rounds = 20;

if (args.TakeWhile(arg => arg != "--").ToArray() is not [var project, .. var flags] || project.StartsWith('-'))
{
    return Usage();
}

for (var i = 0; i < flags.Length; i++)
{
    switch (flags[i])
    {
        case "--baseline" when mode is null && i + 1 < flags.Length:
            mode = flags[i];
            baseline = flags[++i];
            break;
        case "--aa" or "--rdf" when mode is null:
            mode = flags[i];
            break;
        case "--rounds" when i + 1 < flags.Length
            && int.TryParse(flags[i + 1], CultureInfo.InvariantCulture, out rounds)
            && rounds >= 8:
            i++;
            break;
        default:
            return Usage();
    }
}

var k = 0;
var below = 0.0;
var probability = Math.Pow(0.5, rounds);

while (2 * (below + probability) <= 0.01)
{
    below += probability;
    probability *= (double)(rounds - k) / (k + 1);
    k++;
}

var name = Path.GetFileNameWithoutExtension(
    File.Exists(project) ? project : Directory.GetFiles(project, "*.csproj").Single());
Console.CancelKeyPress += (_, e) => e.Cancel = true;
var temp = Directory.CreateTempSubdirectory("fluentendpoints-ab-");
var worktree = Path.Combine(temp.FullName, "baseline");
string? repository = null;
var refused = false;

try
{
    await Console.Error.WriteLineAsync("Building the working tree");
    var candidate = await BuildAsync(project, "b");
    Side a, b;

    if (mode == "--rdf")
    {
        a = new("A", "working tree, --mapping rdf", candidate, ["--mapping", "rdf"]);
        b = new("B", "working tree, --mapping generated", candidate, ["--mapping", "generated"]);
    }
    else if (mode == "--aa")
    {
        a = new("A", "working tree", candidate, []);
        b = new("B", "working tree", candidate, []);
    }
    else
    {
        var root = (await RunAsync("git", ["rev-parse", "--show-toplevel"])).Trim();
        var commit = (await RunAsync("git", ["rev-parse", "--short", baseline])).Trim();
        await RunAsync("git", ["-C", root, "worktree", "add", "--detach", worktree, baseline]);
        repository = root;

        await Console.Error.WriteLineAsync($"Building {baseline} ({commit})");
        a = new(
            "A",
            $"{baseline} ({commit})",
            await BuildAsync(Path.Combine(worktree, Path.GetRelativePath(root, Path.GetFullPath(project))), "a"),
            []);
        b = new("B", "working tree", candidate, []);
    }

    for (var round = 0; round < rounds; round++)
    {
        await Console.Error.WriteLineAsync(FormattableString.Invariant($"Round {round + 1} of {rounds}"));

        foreach (var side in round % 2 == 0 ? new[] { a, b } : [b, a])
        {
            side.Add(
                await RunAsync(
                    "dotnet",
                    [side.Assembly, "measure", .. side.Arguments, .. measureArguments],
                    raisePriority: true));
        }
    }

    Console.WriteLine(
        FormattableString.Invariant(
            $"A: {a.Description}. B: {b.Description}. Rounds: {rounds}, interval [d({k}), d({rounds - k + 1})]. ")
        + $"Measure arguments: {(measureArguments.Length == 0 ? "none" : string.Join(' ', measureArguments))}.");
    Console.WriteLine();
    Console.WriteLine(
        "| Scenario | A ns | B ns | Δ ns [interval] | Δ % | time | A B | B B | bytes | A IL | B IL | IL |");
    Console.WriteLine("|---|---:|---:|---:|---:|---|---:|---:|---|---:|---:|---|");

    foreach (var (scenario, rowsOfB) in b.Rows)
    {
        if (!a.Rows.TryGetValue(scenario, out var rowsOfA))
        {
            continue;
        }

        var time = Compare(rowsOfA, rowsOfB, row => row.Nanoseconds);
        var bytes = Compare(rowsOfA, rowsOfB, row => row.Bytes);
        var il = Compare(rowsOfA, rowsOfB, row => row.JittedIlBytes);
        string[] cells =
        [
            scenario,
            FormattableString.Invariant($"{time.A:N1}"),
            FormattableString.Invariant($"{time.B:N1}"),
            FormattableString.Invariant($"{time.Delta:+#,0.0;-#,0.0;0.0} [{time.Low:N1}, {time.High:N1}]"),
            FormattableString.Invariant($"{time.Delta / time.A:+0.0%;-0.0%;0.0%}"),
            Verdict(time, "faster", "slower"),
            FormattableString.Invariant($"{bytes.A:N1}"),
            FormattableString.Invariant($"{bytes.B:N1}"),
            Verdict(bytes, "fewer", "more"),
            FormattableString.Invariant($"{il.A:N0}"),
            FormattableString.Invariant($"{il.B:N0}"),
            Verdict(il, "fewer", "more"),
        ];

        Console.WriteLine($"| {string.Join(" | ", cells)} |");
    }

    List<string> warnings = refused ? ["the OS refused High priority for the measured processes"] : [];

    foreach (var (side, other) in new[] { (a, b), (b, a) })
    {
        foreach (var (scenario, rows) in side.Rows)
        {
            var jitted = rows.Count(row => row.JittedIlBytes > 0);

            if (!other.Rows.ContainsKey(scenario))
            {
                warnings.Add($"only {side.Name} reports {scenario}");
            }

            if (jitted > 0 && !scenario.StartsWith("Startup.", StringComparison.Ordinal))
            {
                warnings.Add(
                    FormattableString.Invariant(
                        $"{scenario} jitted in {jitted} of {rows.Count} {side.Name} runs (warm-up incomplete)"));
            }
        }
    }

    if (warnings.Count > 0)
    {
        Console.WriteLine();
    }

    foreach (var warning in warnings)
    {
        Console.WriteLine($"- warning: {warning}");
    }
}
finally
{
    if (repository is not null)
    {
        try
        {
            await RunAsync("git", ["-C", repository, "worktree", "remove", "--force", worktree]);
        }
        catch (InvalidOperationException exception)
        {
            await Console.Error.WriteLineAsync(
                $"warning: the worktree was not removed; 'git worktree prune' clears it.{Environment.NewLine}"
                + exception.Message);
        }
    }

    try
    {
        temp.Delete(recursive: true);
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
    {
        await Console.Error.WriteLineAsync($"warning: {temp.FullName} was not deleted: {exception.Message}");
    }
}

return 0;

int Usage()
{
    Console.Error.WriteLine(
        "Usage: FluentEndpoints.Benchmarks.Runner <benchmark project> [--baseline <ref> | --aa | --rdf] "
        + "[--rounds <n>, at least 8] [-- <measure arguments>]");

    return 1;
}

async Task<string> BuildAsync(string path, string output)
{
    var directory = Path.Combine(temp.FullName, output);
    await RunAsync("dotnet", ["build", path, "-c", "Release", "-o", directory]);

    return Path.Combine(directory, $"{name}.dll");
}

async Task<string> RunAsync(string file, string[] arguments, bool raisePriority = false)
{
    using var process = Process.Start(
        new ProcessStartInfo(file, arguments) { RedirectStandardOutput = true, RedirectStandardError = true })!;

    if (raisePriority)
    {
        try
        {
            process.PriorityClass = ProcessPriorityClass.High;
        }
        catch (Win32Exception)
        {
            refused = true;
        }
    }

    var output = process.StandardOutput.ReadToEndAsync();
    var error = process.StandardError.ReadToEndAsync();
    await process.WaitForExitAsync();

    return process.ExitCode == 0
        ? await output
        : throw new InvalidOperationException(
            $"'{file} {string.Join(' ', arguments)}' exited with {process.ExitCode}:"
            + $"{Environment.NewLine}{await output}{await error}");
}

Comparison Compare(List<Row> rowsOfA, List<Row> rowsOfB, Func<Row, double> value)
{
    var differences = rowsOfA
        .Zip(rowsOfB, (first, second) => value(second) - value(first))
        .Order()
        .ToArray();

    return new(
        Median(rowsOfA.Select(value)),
        Median(rowsOfB.Select(value)),
        Median(differences),
        differences[k - 1],
        differences[^k]);
}

static double Median(IEnumerable<double> values)
{
    var sorted = values.Order().ToArray();
    var middle = sorted.Length / 2;

    return sorted.Length % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2;
}

static string Verdict(Comparison comparison, string lower, string higher)
    => comparison.High < 0 ? lower : comparison.Low > 0 ? higher : "same";

readonly record struct Row(double Nanoseconds, double Bytes, double JittedIlBytes);

readonly record struct Comparison(double A, double B, double Delta, double Low, double High);

sealed record Side(string Name, string Description, string Assembly, string[] Arguments)
{
    public OrderedDictionary<string, List<Row>> Rows { get; } = new();

    public void Add(string output)
    {
        foreach (var line in output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var fields = line.Split('\t');

            if (!Rows.TryGetValue(fields[0], out var rows))
            {
                Rows.Add(fields[0], rows = []);
            }

            rows.Add(
                new(
                    double.Parse(fields[1], CultureInfo.InvariantCulture),
                    double.Parse(fields[2], CultureInfo.InvariantCulture),
                    double.Parse(fields[3], CultureInfo.InvariantCulture)));
        }
    }
}
