using FluentEndpoints.Validation;

namespace FluentEndpoints.Tests.Endpoints.Validated;

sealed class Tree
{
    public string Name { get; set; } = "";

    public List<Tree> Children { get; set; } = [];
}

sealed class TreeValidator : Validator<Tree>
{
    public TreeValidator()
    {
        RuleFor(x => x.Name).NotEmpty();
        RuleForEach(x => x.Children).SetValidator<TreeValidator>();
    }
}

sealed class PostTree : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/validated/trees");

    public string Handle(Tree tree) => tree.Name;
}
