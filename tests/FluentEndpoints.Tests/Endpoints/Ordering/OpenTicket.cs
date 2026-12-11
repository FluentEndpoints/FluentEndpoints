using FluentEndpoints.Validation;
using Microsoft.AspNetCore.Http;

namespace FluentEndpoints.Tests.Endpoints.Ordering;

sealed record Ticket(string Note);

sealed class TicketAudit
{
    public int Validations { get; set; }
}

sealed class TicketValidator : Validator<Ticket>
{
    public TicketValidator()
        => RuleFor(x => x.Note).Must((string note, TicketAudit audit) => ++audit.Validations > 0);
}

sealed class OpenTicket : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder
            .MapPost("/ordering/tickets")
            .AddEndpointFilter((context, next) => ValueTask.FromResult<object?>(
                TypedResults.StatusCode(StatusCodes.Status403Forbidden)));

    public string Handle(Ticket ticket) => ticket.Note;
}
