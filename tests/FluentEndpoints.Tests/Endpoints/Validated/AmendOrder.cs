using FluentEndpoints.Validation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FluentEndpoints.Tests.Endpoints.Validated;

sealed record Memo(string Title);

sealed record Amendment(int Id, [FromBody] Memo Memo);

sealed class MemoValidator : Validator<Memo>
{
    public MemoValidator(int maxLength)
        => RuleFor(x => x.Title)
            .NotEmpty()
            .MaxLength(maxLength);
}

sealed class AmendmentValidator : Validator<Amendment>
{
    public AmendmentValidator() => RuleFor(x => x.Memo).SetValidator(new MemoValidator(40));
}

sealed class AmendOrder : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPut("/validated/amendments/{id}");

    public string Handle([AsParameters] Amendment amendment) => $"{amendment.Id}:{amendment.Memo.Title}";
}
