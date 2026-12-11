#!/usr/bin/env bash
set -euo pipefail

repo=$(cd "$(dirname "$0")/.." && pwd)
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT

export NUGET_PACKAGES=$work/packages
feed=$work/feed
consumer=$work/Consumer
tests=$work/Consumer.Tests
module=$work/Consumer.Module
feature=$work/Consumer.Feature
integration=$work/Consumer.Integration
url=http://127.0.0.1:5098

fail() {
    echo "FAIL $*" >&2
    exit 1
}

version=$(dotnet msbuild "$repo/src/FluentEndpoints" -getProperty:PackageVersion) \
    || fail "cannot read the package version: $version"
mkdir "$feed"

for project in FluentEndpoints FluentEndpoints.Validation; do
    echo "== pack $project $version"
    dotnet pack "$repo/src/$project" -c Release -o "$feed" --artifacts-path "$work/artifacts" -warnaserror \
        || fail "dotnet pack src/$project"
done

expected=$(printf '%s\n' FluentEndpoints{,.Validation}."$version".{nupkg,snupkg} | sort)
packed=$(ls "$feed" | sort)
[[ $packed == "$expected" ]] || fail "the feed does not hold exactly the two packages and their symbols:" \
    "missing [$(comm -23 <(echo "$expected") <(echo "$packed") | xargs)]," \
    "unexpected [$(comm -13 <(echo "$expected") <(echo "$packed") | xargs)]"
echo "ok   the feed holds ${packed//$'\n'/, }"

for id in FluentEndpoints FluentEndpoints.Validation; do
    grep -qaF "lib/net11.0/$id.pdb" "$feed/$id.$version.snupkg" \
        || fail "$id.$version.snupkg lacks lib/net11.0/$id.pdb"
done
echo "ok   both symbol packages hold their PDB"

for id in FluentEndpoints FluentEndpoints.Validation; do
    grep -qaF "lib/net11.0/$id.xml" "$feed/$id.$version.nupkg" \
        || fail "$id.$version.nupkg lacks lib/net11.0/$id.xml"
done
echo "ok   both packages hold their XML documentation next to the library"

cat > "$work/nuget.config" << EOF
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="feed" value="$feed" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="feed">
      <package pattern="FluentEndpoints" />
      <package pattern="FluentEndpoints.*" />
    </packageSource>
    <packageSource key="nuget.org">
      <package pattern="*" />
    </packageSource>
  </packageSourceMapping>
</configuration>
EOF

mkdir -p "$consumer/Endpoints" "$tests" "$module" "$feature" "$integration"

cat > "$consumer/Consumer.csproj" << EOF
<Project Sdk="Microsoft.NET.Sdk.Web">

  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
    <ImplicitUsings>disable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>

  <ItemGroup>
    <InternalsVisibleTo Include="Consumer.Tests" />
    <InternalsVisibleTo Include="Consumer.Integration" />
  </ItemGroup>

  <ItemGroup>
    <PackageReference Include="fluentendpoints" Version="$version" />
    <PackageReference Include="FluentEndpoints.Validation" Version="$version" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="../Consumer.Feature/Consumer.Feature.csproj" />
  </ItemGroup>

</Project>
EOF

cat > "$consumer/Program.cs" << 'EOF'
using Consumer.Feature;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddFluentEndpoints();
builder.Services.AddFeature();

var app = builder.Build();
app.MapFluentEndpoints();
app.MapFeature();
app.Run();
EOF

cat > "$consumer/Endpoints/Greet.cs" << 'EOF'
using FluentEndpoints;
using FluentEndpoints.Validation;

namespace Consumer.Endpoints;

sealed record Greeting(string Name);

sealed class GreetingValidator : Validator<Greeting>
{
    public GreetingValidator()
        => RuleFor(x => x.Name)
            .NotEmpty();
}

sealed class Greet : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapPost("/greetings")
            .AddValidation<GreetingValidator>();

    public string Handle(Greeting greeting) => $"Hello, {greeting.Name}";
}
EOF

cat > "$tests/Consumer.Tests.csproj" << 'EOF'
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
    <ImplicitUsings>disable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>

  <ItemGroup>
    <ProjectReference Include="../Consumer/Consumer.csproj" />
  </ItemGroup>

</Project>
EOF

cat > "$tests/Probe.cs" << 'EOF'
using FluentEndpoints;

namespace Consumer.Tests;

sealed class Probe : IEndpoint
{
    public static void Map(IEndpointBuilder builder) => builder.MapGet("/probe");

    public string Handle() => "probe";
}
EOF

cat > "$tests/GreetTests.cs" << 'EOF'
using Consumer.Endpoints;
using Microsoft.Extensions.DependencyInjection;

namespace Consumer.Tests;

public static class GreetTests
{
    public static string Greets() => new Greet().Handle(new Greeting("ada"));

    public static void Register(IServiceCollection services) => services.AddFluentEndpoints();
}
EOF

cat > "$module/Consumer.Module.csproj" << 'EOF'
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
    <ImplicitUsings>disable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <EnableFluentEndpointsGenerator>true</EnableFluentEndpointsGenerator>
  </PropertyGroup>

  <ItemGroup>
    <ProjectReference Include="../Consumer/Consumer.csproj" />
  </ItemGroup>

</Project>
EOF

cat > "$module/Ping.cs" << 'EOF'
using FluentEndpoints;

namespace Consumer.Module.Endpoints;

sealed class Ping : IEndpoint
{
    public static void Map(IEndpointBuilder builder) => builder.MapGet("/ping");

    public string Handle() => "pong";
}
EOF

cat > "$module/ModuleServices.cs" << 'EOF'
using Microsoft.Extensions.DependencyInjection;

namespace Consumer.Module;

public static class ModuleServices
{
    public static IServiceCollection AddModule(this IServiceCollection services)
    {
        services.AddFluentEndpoints();

        return services;
    }
}
EOF

cat > "$feature/Consumer.Feature.csproj" << EOF
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
    <ImplicitUsings>disable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>

  <ItemGroup>
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
  </ItemGroup>

  <ItemGroup>
    <PackageReference Include="FluentEndpoints" Version="$version" />
  </ItemGroup>

</Project>
EOF

cat > "$feature/Status.cs" << 'EOF'
using FluentEndpoints;

namespace Consumer.Feature.Endpoints;

sealed class Status : IEndpoint
{
    public static void Map(IEndpointBuilder builder) => builder.MapGet("/feature/status");

    public string Handle() => "feature";
}
EOF

cat > "$feature/FeatureEndpoints.cs" << 'EOF'
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Consumer.Feature;

public static class FeatureEndpoints
{
    public static IServiceCollection AddFeature(this IServiceCollection services)
    {
        services.AddFluentEndpoints();

        return services;
    }

    public static IEndpointConventionBuilder MapFeature(this IEndpointRouteBuilder routes)
        => routes.MapFluentEndpoints();
}
EOF

cat > "$integration/Consumer.Integration.csproj" << EOF
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net11.0</TargetFramework>
    <ImplicitUsings>disable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <EnableFluentEndpointsGenerator>false</EnableFluentEndpointsGenerator>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="FluentEndpoints" Version="$version" />
    <PackageReference Include="Microsoft.AspNetCore.Mvc.Testing" Version="11.0.0" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="../Consumer/Consumer.csproj" />
  </ItemGroup>

</Project>
EOF

cat > "$integration/Runner.cs" << 'EOF'
using System;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Consumer.Integration;

static class Runner
{
    static async Task Main()
    {
        await using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.ConfigureTestServices(services => services.AddFluentEndpoints()));
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/greetings", new { name = "ada" });

        Console.WriteLine(await response.Content.ReadAsStringAsync());
    }
}
EOF

echo "== restore the consumer from the feed"
dotnet restore "$consumer" || fail "the consumer does not restore from the feed"

missing=()
while read -r id asset; do
    [[ -f $NUGET_PACKAGES/${id,,}/${version,,}/$asset ]] || missing+=("$id.$version.nupkg:$asset")
done << 'EOF'
FluentEndpoints lib/net11.0/FluentEndpoints.dll
FluentEndpoints analyzers/dotnet/roslyn5.12/cs/FluentEndpoints.Generators.dll
FluentEndpoints analyzers/dotnet/roslyn5.12/cs/FluentEndpoints.Generators.CodeFixes.dll
FluentEndpoints buildTransitive/FluentEndpoints.targets
FluentEndpoints.Validation analyzers/dotnet/roslyn5.12/cs/FluentEndpoints.Validation.Analyzers.dll
FluentEndpoints.Validation analyzers/dotnet/roslyn5.12/cs/FluentEndpoints.Validation.Analyzers.CodeFixes.dll
EOF
(( ${#missing[@]} == 0 )) || fail "the packages lack ${missing[*]}"
[[ ! -e $NUGET_PACKAGES/fluentendpoints/${version,,}/build ]] \
    || fail "the FluentEndpoints package has a build folder, which NuGet ignores next to buildTransitive"
echo "ok   the packages hold the library, the generator, the code fixes, the targets and the validation analyzers"

for id in FluentEndpoints FluentEndpoints.Validation; do
    cmp -s "$NUGET_PACKAGES/${id,,}/${version,,}/README.md" "$repo/README.md" \
        || fail "the README.md of $id.$version.nupkg differs from the repository's"
done
if relative=$(grep -oE '\]\([^)]*\)|^ {0,3}\[[^]]+\]:[[:space:]]*[^[:space:]]+' "$repo/README.md" \
    | sed -E 's/^\]\((.*)\)$/\1/; s/^ {0,3}\[[^]]+\]:[[:space:]]*//' \
    | grep -vE '^(https://|#)'); then
    fail "the README links to targets that nuget.org cannot resolve: ${relative//$'\n'/ }"
fi
echo "ok   both packages hold the repository's README, whose links are absolute https:// or # links"

generator_loads() {
    local analyzers
    analyzers=$(dotnet msbuild "$1" -t:ResolvePackageDependenciesForBuild -p:DesignTimeBuild=true -getItem:Analyzer \
        "${@:2}") || fail "the design-time build of $1 failed: $analyzers"
    grep -qF 'FluentEndpoints.Generators.dll' <<< "$analyzers"
}

echo "== build the consumer"
dotnet build "$consumer" -c Release --no-restore -warnaserror -p:EmitCompilerGeneratedFiles=true \
    || fail "the consumer does not build with -warnaserror"
grep -rq --include='*.cs' AddFluentEndpoints "$consumer/obj" \
    || fail "the consumer's generated output in obj lacks AddFluentEndpoints"
echo "ok   the consumer builds with -warnaserror and generates its entry points"

echo "== build a test project that sees the consumer's internals"
dotnet build "$tests" -c Release -warnaserror -p:EmitCompilerGeneratedFiles=true \
    || fail "the test project does not build with -warnaserror"
if leaked=$(find "$tests/obj" -path '*generated/FluentEndpoints.Generators*' -name '*.cs' | grep .); then
    fail "the test project ran the generator: $leaked"
fi
echo "ok   the test project builds with -warnaserror and runs no generator"

echo "== build a module that opts in to the generator"
dotnet build "$module" -c Release -warnaserror -p:EmitCompilerGeneratedFiles=true \
    || fail "the module does not build with -warnaserror"
find "$module/obj" -name 'Consumer.Module.Endpoints.Ping.Endpoint.g.cs' | grep -q . \
    || fail "the module's generated output in obj lacks Consumer.Module.Endpoints.Ping.Endpoint.g.cs"
echo "ok   the module builds with -warnaserror and generates its endpoint"

echo "== build the integration project against the consumer's internals"
if output=$(dotnet build "$integration" -c Release -warnaserror -p:EnableFluentEndpointsGenerator=true 2>&1); then
    fail "the integration project builds with its own generator on, so its AddFluentEndpoints is not ambiguous"
fi
grep -qF "error CS0121" <<< "$output" || fail "the integration project fails without CS0121: $output"
echo "ok   the integration project fails with error CS0121 when its own generator is on"

dotnet build "$integration" -c Release -warnaserror || fail "the integration project does not build with -warnaserror"
echo "ok   the integration project builds with -warnaserror"

greeting=$(cd "$integration/bin/Release/net11.0" && dotnet Consumer.Integration.dll 2>&1) \
    || fail "the integration project fails: $greeting"
grep -qxF 'Hello, ada' <<< "$greeting" || fail "the integration project did not print 'Hello, ada': $greeting"
echo "ok   the integration project printed 'Hello, ada'"

generator_loads "$consumer" || fail "a design-time build of the consumer lacks FluentEndpoints.Generators.dll"
echo "ok   a design-time build of the consumer holds the generator"

generator_loads "$consumer" -p:EnableFluentEndpointsGenerator=false \
    && fail "EnableFluentEndpointsGenerator=false leaves the generator in the consumer"
echo "ok   EnableFluentEndpointsGenerator=false removes the generator from the consumer"

generator_loads "$tests" && fail "a design-time build of the test project holds the generator"
echo "ok   a design-time build of the test project holds no generator"

generator_loads "$module" || fail "a design-time build of the module lacks FluentEndpoints.Generators.dll"
echo "ok   a design-time build of the module holds the generator"

curl -s -o /dev/null -m 5 "$url" && fail "something already answers on $url"

echo "== run the consumer on $url"
ASPNETCORE_HTTP_PORTS='' dotnet "$consumer/bin/Release/net11.0/Consumer.dll" --urls "$url" \
    --Logging:LogLevel:Default=Warning &
server=$!
trap 'kill "$server" 2> /dev/null || true; wait; rm -rf "$work"' EXIT

for (( attempt = 1; ; attempt++ )); do
    kill -0 "$server" 2> /dev/null || fail "the consumer exited"
    curl -s -o /dev/null -m 5 "$url" && break
    (( attempt < 30 )) || fail "the consumer does not answer on $url"
    sleep 1
done

body=$(curl -sS -m 10 --fail-with-body --json '{"name":"ada"}' "$url/greetings") \
    || fail "POST /greetings: $body"
[[ $body == 'Hello, ada' ]] || fail "POST /greetings answered '$body' instead of 'Hello, ada'"
echo "ok   POST /greetings answered '$body'"

body=$(curl -sS -m 10 --fail-with-body "$url/feature/status") || fail "GET /feature/status: $body"
[[ $body == 'feature' ]] || fail "GET /feature/status answered '$body' instead of 'feature'"
echo "ok   GET /feature/status answered '$body'"

response=$(curl -sS -m 10 -w '\n%{http_code}' --json '{"name":""}' "$url/greetings") \
    || fail "POST /greetings with an empty name: curl failed"
status=${response##*$'\n'}
body=${response%$'\n'*}
[[ $status == 400 && $body == *'"name"'* ]] \
    || fail "POST /greetings with an empty name answered $status '$body' instead of 400 with a name error"
echo "ok   POST /greetings with an empty name answered 400 $body"
